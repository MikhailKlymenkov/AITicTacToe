using System.Collections.Concurrent;
using AITicTacToe.Api.Ai;
using AITicTacToe.Api.Domain;

namespace AITicTacToe.Api.Services;

/// <summary>
/// Placeholder game service. Games live in memory only (no persistence in phase 1).
/// <see cref="Game"/> guards its own state, so this class needs no locking.
/// </summary>
public sealed class InMemoryGameService(
    IAiEngine aiEngine,
    IAiTurnScheduler aiTurns,
    ILogger<InMemoryGameService> logger) : IGameService
{
    private readonly ConcurrentDictionary<Guid, Game> _games = new();

    public GameSnapshot CreateGame(PlayerKind firstPlayer)
    {
        var game = new Game(firstPlayer);
        _games[game.Id] = game;

        var state = game.Snapshot();
        ScheduleAiTurnIfDue(state);
        return state;
    }

    public GameSnapshot? GetGame(Guid id) => _games.GetValueOrDefault(id)?.Snapshot();

    public MoveResult MakeMove(Guid id, int row, int column)
    {
        if (!_games.TryGetValue(id, out var game))
            return new(null, MoveError.GameNotFound);

        var (error, state) = game.TryPlace(game.HumanSymbol, row, column);
        if (error == MoveError.None)
            ScheduleAiTurnIfDue(state);
        return new(state, error);
    }

    public async Task<GameSnapshot?> PlayAiTurnAsync(Guid id, CancellationToken cancellationToken)
    {
        if (!_games.TryGetValue(id, out var game))
            return null;

        var before = game.Snapshot();
        if (!IsAiTurn(before))
            return null;

        // The engine works on the immutable snapshot, without holding any lock, so it may take its time.
        BoardPosition? move;
        try
        {
            move = await aiEngine.SelectMoveAsync(before, cancellationToken);
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogError(ex, "AI engine failed in game {GameId}", id);
            return game.RecordAiFailure(AiMoveFailureReason.Error, before.Version);
        }

        if (move is not { } position)
            return game.RecordAiFailure(AiMoveFailureReason.NoMove, before.Version);

        var (error, after) = game.TryPlace(game.AiSymbol, position.Row, position.Column, expectedVersion: before.Version);
        switch (error)
        {
            case MoveError.None:
                return after;

            case MoveError.OutOfBounds or MoveError.CellOccupied:
                logger.LogWarning("AI engine chose an invalid cell ({Row}, {Column}) in game {GameId}: {Error}",
                    position.Row, position.Column, id, error);
                return game.RecordAiFailure(AiMoveFailureReason.InvalidMove, before.Version);

            default:
                // The game moved on (or ended) while the engine was thinking; clients already have that state.
                return null;
        }
    }

    public GameSnapshot? RetryAiTurn(Guid id)
    {
        if (!_games.TryGetValue(id, out var game))
            return null;

        var state = game.ClearAiFailure();
        ScheduleAiTurnIfDue(state);
        return state;
    }

    private static bool IsAiTurn(GameSnapshot state) => state.Status == GameStatus.InProgress && !state.IsHumanTurn;

    private void ScheduleAiTurnIfDue(GameSnapshot state)
    {
        if (IsAiTurn(state))
            aiTurns.Schedule(state.Id);
    }
}

using AITicTacToe.AiEngine;
using AITicTacToe.Domain;
using AITicTacToe.Api.Services;
using Microsoft.Extensions.Logging.Abstractions;

namespace AITicTacToe.Api.Tests.Services;

/// <summary>Gameplay flow through the game service, with the AI turns the background worker would play run by hand.</summary>
public class InMemoryGameServiceTests
{
    private readonly RecordingScheduler _scheduler = new();
    private readonly ManualClock _clock = new();

    private InMemoryGameService CreateService(IAiEngine? engine = null) =>
        new(engine ?? new FixedMovesEngine(), _scheduler, _clock, NullLogger<InMemoryGameService>.Instance);

    [Fact]
    public async Task When_the_AI_starts_it_opens_the_game_and_then_answers_every_human_move()
    {
        // The human (O) completes row 0 while the AI (X) plays in the middle without a line of five.
        BoardPosition[] aiMoves = [new(3, 3), new(3, 4), new(4, 3), new(4, 4), new(2, 3)];
        var service = CreateService(new FixedMovesEngine(aiMoves));

        var created = service.CreateGame(PlayerKind.Ai);
        Assert.Equal([created.Id], _scheduler.TakeAll());
        Assert.False(created.IsHumanTurn);
        Assert.Equal(MoveError.NotYourTurn, service.MakeMove(created.Id, 0, 0).Error);

        var opening = await service.PlayAiTurnAsync(created.Id, CancellationToken.None);
        Assert.NotNull(opening);
        Assert.Equal(PlayerSymbol.X, opening[3, 3]);
        Assert.True(opening.IsHumanTurn);

        for (var column = 0; column < 4; column++)
        {
            Assert.Equal(MoveError.None, service.MakeMove(created.Id, 0, column).Error);
            Assert.Equal([created.Id], _scheduler.TakeAll());

            var answered = await service.PlayAiTurnAsync(created.Id, CancellationToken.None);
            var expected = aiMoves[column + 1];
            Assert.Equal(PlayerSymbol.X, answered![expected.Row, expected.Column]);
            Assert.True(answered.IsHumanTurn);
        }

        var final = service.MakeMove(created.Id, 0, 4);

        Assert.Equal(MoveError.None, final.Error);
        Assert.Equal(GameStatus.OWon, final.Game!.Status);
        Assert.Empty(_scheduler.TakeAll());
        Assert.Null(await service.PlayAiTurnAsync(created.Id, CancellationToken.None));
    }

    [Fact]
    public async Task When_the_human_starts_the_AI_waits_for_the_first_move()
    {
        var service = CreateService(new FixedMovesEngine(new BoardPosition(3, 3)));

        var created = service.CreateGame(PlayerKind.Human);
        Assert.Empty(_scheduler.TakeAll());
        Assert.Null(await service.PlayAiTurnAsync(created.Id, CancellationToken.None));

        service.MakeMove(created.Id, 0, 0);
        Assert.Equal([created.Id], _scheduler.TakeAll());

        var answered = await service.PlayAiTurnAsync(created.Id, CancellationToken.None);
        Assert.Equal(PlayerSymbol.O, answered![3, 3]);
        Assert.Equal(2, answered.MarkCount());
    }

    [Fact]
    public async Task A_human_win_ends_the_game_without_scheduling_the_AI()
    {
        var service = CreateService(new FixedMovesEngine(new BoardPosition(7, 0), new(7, 1), new(7, 2), new(7, 3)));
        var game = service.CreateGame(PlayerKind.Human);

        for (var column = 0; column < 4; column++)
        {
            service.MakeMove(game.Id, 0, column);
            await service.PlayAiTurnAsync(game.Id, CancellationToken.None);
        }
        _scheduler.TakeAll();

        var result = service.MakeMove(game.Id, 0, 4);

        Assert.Equal(GameStatus.XWon, result.Game!.Status);
        Assert.Empty(_scheduler.TakeAll());
        Assert.Equal(MoveError.GameFinished, service.MakeMove(game.Id, 5, 5).Error);
    }

    [Fact]
    public void Moves_in_a_game_that_does_not_exist_are_rejected()
    {
        Assert.Equal(MoveError.GameNotFound, CreateService().MakeMove(Guid.NewGuid(), 0, 0).Error);
    }

    [Fact]
    public async Task An_AI_with_no_move_ends_the_game()
    {
        var service = CreateService(new FixedMovesEngine());
        var game = service.CreateGame(PlayerKind.Ai);

        var state = await service.PlayAiTurnAsync(game.Id, CancellationToken.None);

        Assert.Equal(GameStatus.Aborted, state!.Status);
        Assert.Equal(AiMoveFailureReason.NoMove, state.AiFailure);
    }

    [Fact]
    public async Task An_AI_move_to_an_occupied_cell_is_rejected_like_a_human_one_and_ends_the_game()
    {
        var service = CreateService(new FixedMovesEngine(new BoardPosition(0, 0)));
        var game = service.CreateGame(PlayerKind.Human);
        service.MakeMove(game.Id, 0, 0);

        var state = await service.PlayAiTurnAsync(game.Id, CancellationToken.None);

        Assert.Equal(GameStatus.Aborted, state!.Status);
        Assert.Equal(AiMoveFailureReason.InvalidMove, state.AiFailure);
        Assert.Equal(PlayerSymbol.X, state[0, 0]);
    }

    [Fact]
    public async Task An_AI_engine_error_ends_the_game()
    {
        var service = CreateService(new ThrowingEngine());
        var game = service.CreateGame(PlayerKind.Ai);

        var state = await service.PlayAiTurnAsync(game.Id, CancellationToken.None);

        Assert.Equal(GameStatus.Aborted, state!.Status);
        Assert.Equal(AiMoveFailureReason.Error, state.AiFailure);
    }

    [Fact]
    public async Task Restarting_with_the_AI_first_schedules_its_opening_move()
    {
        var service = CreateService(new FixedMovesEngine(new BoardPosition(3, 3)));
        var game = service.CreateGame(PlayerKind.Human);
        service.MakeMove(game.Id, 0, 0);
        _scheduler.TakeAll();

        var restarted = service.RestartGame(game.Id, PlayerKind.Ai);

        Assert.Equal(0, restarted!.MarkCount());
        Assert.Equal([game.Id], _scheduler.TakeAll());
        var opening = await service.PlayAiTurnAsync(game.Id, CancellationToken.None);
        Assert.Equal(PlayerSymbol.X, opening![3, 3]);
    }

    [Fact]
    public void Restarting_with_the_human_first_waits_for_the_human()
    {
        var service = CreateService();
        var game = service.CreateGame(PlayerKind.Ai);
        _scheduler.TakeAll();

        var restarted = service.RestartGame(game.Id, PlayerKind.Human);

        Assert.True(restarted!.IsHumanTurn);
        Assert.Empty(_scheduler.TakeAll());
    }

    [Fact]
    public void Restarting_a_game_that_does_not_exist_returns_nothing()
    {
        Assert.Null(CreateService().RestartGame(Guid.NewGuid(), PlayerKind.Human));
    }

    [Fact]
    public async Task An_AI_move_still_being_worked_out_when_the_game_restarts_is_dropped()
    {
        var engine = new GatedEngine(new BoardPosition(0, 0));
        var service = CreateService(engine);
        var game = service.CreateGame(PlayerKind.Ai);

        var oldTurn = service.PlayAiTurnAsync(game.Id, CancellationToken.None);
        service.RestartGame(game.Id, PlayerKind.Ai);
        engine.Release();

        Assert.Null(await oldTurn);
        var state = service.GetGame(game.Id)!;
        Assert.Null(state[0, 0]);
        Assert.Equal(0, state.MarkCount());
    }

    [Fact]
    public void Idle_games_are_removed_and_active_ones_kept()
    {
        var service = CreateService();
        var idle = service.CreateGame(PlayerKind.Human);
        var active = service.CreateGame(PlayerKind.Human);

        _clock.Advance(TimeSpan.FromHours(23));
        service.MakeMove(active.Id, 0, 0);
        _clock.Advance(TimeSpan.FromHours(2));

        var removed = service.RemoveIdleGames(_clock.Now - TimeSpan.FromHours(24));

        Assert.Equal([idle.Id], removed);
        Assert.Null(service.GetGame(idle.Id));
        Assert.NotNull(service.GetGame(active.Id));
        Assert.Equal(MoveError.GameNotFound, service.MakeMove(idle.Id, 0, 0).Error);
    }

    private sealed class RecordingScheduler : IAiTurnScheduler
    {
        private readonly List<Guid> _scheduled = [];

        public void Schedule(Guid gameId) => _scheduled.Add(gameId);

        /// <summary>Returns the turns scheduled since the last call.</summary>
        public Guid[] TakeAll()
        {
            var taken = _scheduled.ToArray();
            _scheduled.Clear();
            return taken;
        }
    }

    /// <summary>Plays the given moves in order, then has none.</summary>
    private sealed class FixedMovesEngine(params BoardPosition[] moves) : IAiEngine
    {
        private readonly Queue<BoardPosition> _moves = new(moves);

        public Task<BoardPosition?> SelectMoveAsync(GameSnapshot game, CancellationToken cancellationToken) =>
            Task.FromResult<BoardPosition?>(_moves.TryDequeue(out var move) ? move : null);
    }

    private sealed class ThrowingEngine : IAiEngine
    {
        public Task<BoardPosition?> SelectMoveAsync(GameSnapshot game, CancellationToken cancellationToken) =>
            throw new InvalidOperationException("Engine crashed");
    }

    /// <summary>Answers with a fixed move, but only once released, to simulate an engine that takes its time.</summary>
    private sealed class GatedEngine(BoardPosition move) : IAiEngine
    {
        private readonly TaskCompletionSource _gate = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public void Release() => _gate.SetResult();

        public async Task<BoardPosition?> SelectMoveAsync(GameSnapshot game, CancellationToken cancellationToken)
        {
            await _gate.Task;
            return move;
        }
    }
}

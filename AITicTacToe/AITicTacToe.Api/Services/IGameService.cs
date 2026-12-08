using AITicTacToe.Api.Domain;

namespace AITicTacToe.Api.Services;

/// <param name="Game">State after the attempt; <c>null</c> only for <see cref="MoveError.GameNotFound"/>.</param>
public readonly record struct MoveResult(GameSnapshot? Game, MoveError Error)
{
    public bool Succeeded => Error == MoveError.None;
}

/// <summary>Game use cases. Callers get immutable <see cref="GameSnapshot"/>s, never the live <see cref="Game"/>.</summary>
public interface IGameService
{
    /// <summary>Creates a game. If the AI moves first, its turn is scheduled in the background.</summary>
    GameSnapshot CreateGame(PlayerKind firstPlayer);

    GameSnapshot? GetGame(Guid id);

    /// <summary>Applies the human's move only. The AI's answer is scheduled in the background.</summary>
    MoveResult MakeMove(Guid id, int row, int column);

    /// <summary>
    /// Lets the AI take its turn. Returns the state to tell clients about: after the AI's move, or with
    /// <see cref="GameSnapshot.AiFailure"/> set when it could not move. Returns <c>null</c> when there is
    /// nothing to report (not the AI's turn, or the game changed in the meantime).
    /// </summary>
    Task<GameSnapshot?> PlayAiTurnAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>Clears a failed AI turn and schedules it again. Returns <c>null</c> if the game does not exist.</summary>
    GameSnapshot? RetryAiTurn(Guid id);
}

using AITicTacToe.Domain;

namespace AITicTacToe.AiEngine;

/// <summary>
/// Extension point for the AI Engine. Implementations pick a move for the player whose turn it is, or return
/// <c>null</c> when they have no move to offer. The API calls it off the request path, on a background worker, with
/// an immutable snapshot, so an implementation may take its time and needs no synchronization. The move is validated
/// by the game like a human's; an invalid one ends the game (<see cref="GameStatus.Aborted"/>).
/// </summary>
public interface IAiEngine
{
    Task<BoardPosition?> SelectMoveAsync(GameSnapshot game, CancellationToken cancellationToken);
}

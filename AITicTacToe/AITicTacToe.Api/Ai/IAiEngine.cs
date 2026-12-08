using AITicTacToe.Api.Domain;

namespace AITicTacToe.Api.Ai;

public readonly record struct BoardPosition(int Row, int Column);

/// <summary>
/// Extension point for the AI Engine (future phases). Implementations pick a move for the player
/// whose turn it is, or return <c>null</c> when they have no move to offer. Called off the request
/// path (see <see cref="Services.AiTurnWorker"/>) with an immutable snapshot, so an implementation
/// may take its time and needs no synchronization.
/// </summary>
public interface IAiEngine
{
    Task<BoardPosition?> SelectMoveAsync(GameSnapshot game, CancellationToken cancellationToken);
}

using AITicTacToe.Api.Domain;

namespace AITicTacToe.Api.Ai;

/// <summary>
/// Phase 1 stand-in: the AI never moves. Replace the registration in Program.cs with the real AI Engine later.
/// </summary>
public sealed class PlaceholderAiEngine : IAiEngine
{
    public Task<BoardPosition?> SelectMoveAsync(GameSnapshot game, CancellationToken cancellationToken) =>
        Task.FromResult<BoardPosition?>(null);
}

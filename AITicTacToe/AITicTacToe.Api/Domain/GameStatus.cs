namespace AITicTacToe.Api.Domain;

/// <summary>
/// Phase 1 produces only <see cref="InProgress"/> and <see cref="Aborted"/>. The win and draw values are part of the
/// contract so the Frontend can already render them once win detection exists.
/// </summary>
public enum GameStatus
{
    InProgress,
    XWon,
    OWon,
    Draw,

    /// <summary>The AI could not take its turn (see <see cref="GameSnapshot.AiFailure"/>); a new game must be started.</summary>
    Aborted
}

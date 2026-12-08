namespace AITicTacToe.Api.Domain;

/// <summary>
/// Only <see cref="InProgress"/> is produced in phase 1. The remaining values are part of the
/// contract so the Frontend can already render them once win detection exists.
/// </summary>
public enum GameStatus
{
    InProgress,
    XWon,
    OWon,
    Draw
}

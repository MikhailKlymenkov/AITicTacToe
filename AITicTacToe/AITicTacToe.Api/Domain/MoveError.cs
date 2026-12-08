namespace AITicTacToe.Api.Domain;

public enum MoveError
{
    None,
    GameNotFound,
    OutOfBounds,
    CellOccupied,
    NotYourTurn,
    GameFinished,

    /// <summary>The game changed after the mover looked at it (see <c>expectedVersion</c> of <see cref="Game.TryPlace"/>).</summary>
    StateChanged
}

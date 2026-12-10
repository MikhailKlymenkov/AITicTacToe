namespace AITicTacToe.Api.Domain;

public enum GameStatus
{
    InProgress,
    XWon,
    OWon,

    /// <summary>Nobody can get five in a row anymore; this includes a full board.</summary>
    Draw,

    /// <summary>The AI could not take its turn (see <see cref="GameSnapshot.AiFailure"/>); a new game must be started.</summary>
    Aborted
}

namespace AITicTacToe.Api.Domain;

/// <summary>Why the AI could not take its turn. The game waits for a retry.</summary>
public enum AiMoveFailureReason
{
    /// <summary>The engine returned no move.</summary>
    NoMove,

    /// <summary>The engine chose a cell that is off the board or occupied.</summary>
    InvalidMove,

    /// <summary>The engine threw an exception (details are logged, not exposed).</summary>
    Error
}

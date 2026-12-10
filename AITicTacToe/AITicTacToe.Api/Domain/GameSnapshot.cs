namespace AITicTacToe.Api.Domain;

/// <summary>An immutable copy of a <see cref="Game"/>'s state at one moment; safe to read from any thread.</summary>
public sealed class GameSnapshot
{
    private readonly PlayerSymbol?[,] _cells;

    /// <param name="cells">Board contents; copied, so later changes to the array do not affect the snapshot.</param>
    public GameSnapshot(
        Guid id,
        long version,
        PlayerSymbol humanSymbol,
        PlayerSymbol currentPlayer,
        GameStatus status,
        AiMoveFailureReason? aiFailure,
        IReadOnlyList<BoardPosition> winningLine,
        PlayerSymbol?[,] cells)
    {
        Id = id;
        Version = version;
        HumanSymbol = humanSymbol;
        CurrentPlayer = currentPlayer;
        Status = status;
        AiFailure = aiFailure;
        WinningLine = winningLine;
        _cells = (PlayerSymbol?[,])cells.Clone();
    }

    public Guid Id { get; }

    /// <summary>Increases with every change of the game, so newer and older snapshots can be told apart.</summary>
    public long Version { get; }

    public PlayerSymbol HumanSymbol { get; }
    public PlayerSymbol AiSymbol => GameRules.Opponent(HumanSymbol);
    public PlayerSymbol CurrentPlayer { get; }
    public GameStatus Status { get; }

    /// <summary>Why the AI could not take its turn; set only when <see cref="Status"/> is <see cref="GameStatus.Aborted"/>.</summary>
    public AiMoveFailureReason? AiFailure { get; }

    /// <summary>The cells of the line that won the game (five or more); empty unless X or O won.</summary>
    public IReadOnlyList<BoardPosition> WinningLine { get; }

    public bool IsHumanTurn => CurrentPlayer == HumanSymbol;

    public PlayerSymbol? this[int row, int column] => _cells[row, column];
}

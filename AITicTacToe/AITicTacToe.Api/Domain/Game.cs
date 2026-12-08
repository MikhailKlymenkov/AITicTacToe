namespace AITicTacToe.Api.Domain;

/// <summary>
/// A Human vs AI game session. Whoever moves first plays X.
/// Thread-safe: mutable state is private and guarded by a private lock. Read it through
/// <see cref="Snapshot"/>; every change increments the version.
/// Phase 1 has no win or draw detection; it belongs in <see cref="TryPlace"/>.
/// </summary>
public sealed class Game
{
    private readonly Lock _sync = new();
    private readonly PlayerSymbol?[,] _cells = new PlayerSymbol?[GameRules.BoardSize, GameRules.BoardSize];
    private long _version;
    private PlayerSymbol _currentPlayer = PlayerSymbol.X;
    private GameStatus _status = GameStatus.InProgress;
    private int _moveCount;
    private AiMoveFailureReason? _aiFailure;

    public Game(PlayerKind firstPlayer)
    {
        Id = Guid.NewGuid();
        HumanSymbol = firstPlayer == PlayerKind.Human ? PlayerSymbol.X : PlayerSymbol.O;
    }

    public Guid Id { get; }
    public PlayerSymbol HumanSymbol { get; }
    public PlayerSymbol AiSymbol => GameRules.Opponent(HumanSymbol);

    public GameSnapshot Snapshot()
    {
        lock (_sync)
        {
            return CreateSnapshot();
        }
    }

    /// <summary>
    /// Places <paramref name="player"/>'s symbol if the move is legal, and passes the turn.
    /// Validation and placement happen atomically.
    /// </summary>
    /// <param name="expectedVersion">
    /// If given, the move is rejected with <see cref="MoveError.StateChanged"/> unless the game is still at this version,
    /// i.e. nothing changed since the mover looked at it.
    /// </param>
    /// <returns>The outcome, and the state right after it (unchanged when the move was rejected).</returns>
    public (MoveError Error, GameSnapshot State) TryPlace(PlayerSymbol player, int row, int column, long? expectedVersion = null)
    {
        lock (_sync)
        {
            var error = Validate(player, row, column, expectedVersion);
            if (error == MoveError.None)
            {
                _cells[row, column] = player;
                _moveCount++;
                _currentPlayer = GameRules.Opponent(player);
                _aiFailure = null;
                _version++;
            }

            return (error, CreateSnapshot());
        }
    }

    /// <summary>
    /// Records that the AI could not take its turn. Ignored (returns <c>null</c>) if the game changed since
    /// <paramref name="expectedVersion"/> or it is not the AI's turn.
    /// </summary>
    public GameSnapshot? RecordAiFailure(AiMoveFailureReason reason, long expectedVersion)
    {
        lock (_sync)
        {
            if (_version != expectedVersion || _status != GameStatus.InProgress || _currentPlayer != AiSymbol)
                return null;

            _aiFailure = reason;
            _version++;
            return CreateSnapshot();
        }
    }

    /// <summary>Clears a recorded AI failure so the AI's turn can be retried.</summary>
    public GameSnapshot ClearAiFailure()
    {
        lock (_sync)
        {
            if (_aiFailure is not null)
            {
                _aiFailure = null;
                _version++;
            }

            return CreateSnapshot();
        }
    }

    private MoveError Validate(PlayerSymbol player, int row, int column, long? expectedVersion)
    {
        if (_status != GameStatus.InProgress)
            return MoveError.GameFinished;
        if (expectedVersion is { } expected && expected != _version)
            return MoveError.StateChanged;
        if (player != _currentPlayer)
            return MoveError.NotYourTurn;
        if (!GameRules.IsInBounds(row, column))
            return MoveError.OutOfBounds;
        if (_cells[row, column] is not null)
            return MoveError.CellOccupied;
        return MoveError.None;
    }

    // Callers hold _sync.
    private GameSnapshot CreateSnapshot() =>
        new(Id, _version, HumanSymbol, _currentPlayer, _status, _moveCount, _aiFailure, _cells);
}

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
    private readonly TimeProvider _clock;
    private readonly PlayerSymbol?[,] _cells = new PlayerSymbol?[GameRules.BoardSize, GameRules.BoardSize];
    private long _version;
    private DateTimeOffset _lastChangedAt;
    private bool _expired;
    private PlayerSymbol _currentPlayer = PlayerSymbol.X;
    private GameStatus _status = GameStatus.InProgress;
    private int _moveCount;
    private AiMoveFailureReason? _aiFailure;

    public Game(PlayerKind firstPlayer, TimeProvider clock)
    {
        _clock = clock;
        _lastChangedAt = clock.GetUtcNow();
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
                Changed();
            }

            return (error, CreateSnapshot());
        }
    }

    /// <summary>
    /// Ends the game because the AI could not take its turn (<see cref="GameStatus.Aborted"/>). Ignored (returns
    /// <c>null</c>) if the game changed since <paramref name="expectedVersion"/> or it is not the AI's turn.
    /// </summary>
    public GameSnapshot? AbortOnAiFailure(AiMoveFailureReason reason, long expectedVersion)
    {
        lock (_sync)
        {
            if (_expired || _version != expectedVersion || _status != GameStatus.InProgress || _currentPlayer != AiSymbol)
                return null;

            _status = GameStatus.Aborted;
            _aiFailure = reason;
            Changed();
            return CreateSnapshot();
        }
    }

    /// <summary>
    /// Marks the game expired if it has not changed since <paramref name="idleSince"/>. From then on it rejects every
    /// change as <see cref="MoveError.GameNotFound"/>, so a move racing with the expiry either lands first (and keeps
    /// the game alive) or fails; it never lands in a game that is being removed.
    /// </summary>
    /// <returns>Whether the game is expired.</returns>
    public bool TryExpire(DateTimeOffset idleSince)
    {
        lock (_sync)
        {
            if (_lastChangedAt <= idleSince)
                _expired = true;
            return _expired;
        }
    }

    private MoveError Validate(PlayerSymbol player, int row, int column, long? expectedVersion)
    {
        if (_expired)
            return MoveError.GameNotFound;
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
    private void Changed()
    {
        _version++;
        _lastChangedAt = _clock.GetUtcNow();
    }

    // Callers hold _sync.
    private GameSnapshot CreateSnapshot() =>
        new(Id, _version, HumanSymbol, _currentPlayer, _status, _moveCount, _aiFailure, _cells);
}

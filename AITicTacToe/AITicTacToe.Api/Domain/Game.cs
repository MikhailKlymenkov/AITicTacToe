namespace AITicTacToe.Api.Domain;

/// <summary>
/// A Human vs AI game session and the authority on its rules: X moves first, players alternate, a move must go to an
/// empty cell, and <see cref="GameRules.WinLength"/> or more in a row wins (see <see cref="BoardJudge"/>).
/// Thread-safe: mutable state is private and guarded by a private lock. Read it through
/// <see cref="Snapshot"/>; every change increments the version.
/// </summary>
public sealed class Game
{
    private readonly Lock _sync = new();
    private readonly TimeProvider _clock;
    private readonly PlayerSymbol?[,] _cells = new PlayerSymbol?[GameRules.BoardSize, GameRules.BoardSize];
    private long _version;
    private DateTimeOffset _lastChangedAt;
    private bool _expired;
    private PlayerSymbol _humanSymbol;
    private PlayerSymbol _currentPlayer;
    private GameStatus _status;
    private AiMoveFailureReason? _aiFailure;
    private IReadOnlyList<BoardPosition> _winningLine = [];

    public Game(PlayerKind firstPlayer, TimeProvider clock)
    {
        _clock = clock;
        _lastChangedAt = clock.GetUtcNow();
        Id = Guid.NewGuid();
        Reset(firstPlayer);
    }

    public Guid Id { get; }

    public GameSnapshot Snapshot()
    {
        lock (_sync)
        {
            return CreateSnapshot();
        }
    }

    /// <summary>
    /// Places <paramref name="player"/>'s symbol if the move is legal, passes the turn, and ends the game on a win or
    /// a draw. Validation, placement and judging happen atomically.
    /// </summary>
    /// <param name="player">
    /// Who moves. The game maps it to a symbol itself, so a mover can never place the other side's symbol,
    /// even if a restart swapped the symbols meanwhile.
    /// </param>
    /// <param name="expectedVersion">
    /// If given, the move is rejected with <see cref="MoveError.StateChanged"/> unless the game is still at this version,
    /// i.e. nothing changed since the mover looked at it.
    /// </param>
    /// <returns>The outcome, and the state right after it (unchanged when the move was rejected).</returns>
    public (MoveError Error, GameSnapshot State) TryPlace(PlayerKind player, int row, int column, long? expectedVersion = null)
    {
        lock (_sync)
        {
            var symbol = SymbolOf(player);
            var error = Validate(symbol, row, column, expectedVersion);
            if (error == MoveError.None)
            {
                _cells[row, column] = symbol;
                _currentPlayer = GameRules.Opponent(symbol);

                _winningLine = BoardJudge.FindWinningLine(_cells, new BoardPosition(row, column));
                if (_winningLine.Count > 0)
                    _status = symbol == PlayerSymbol.X ? GameStatus.XWon : GameStatus.OWon;
                else if (!BoardJudge.CanAnyoneStillWin(_cells, _currentPlayer))
                    _status = GameStatus.Draw;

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
            if (_expired || _version != expectedVersion || _status != GameStatus.InProgress
                || _currentPlayer != SymbolOf(PlayerKind.Ai))
                return null;

            _status = GameStatus.Aborted;
            _aiFailure = reason;
            Changed();
            return CreateSnapshot();
        }
    }

    /// <summary>
    /// Starts the game over on an empty board, whatever its state, with <paramref name="firstPlayer"/> playing X.
    /// The version keeps increasing, so clients can tell the new round from the old one.
    /// An AI move still being worked out for the old round is rejected, as its <c>expectedVersion</c> no longer matches.
    /// </summary>
    /// <returns>The new state, or <c>null</c> if the game has expired.</returns>
    public GameSnapshot? Restart(PlayerKind firstPlayer)
    {
        lock (_sync)
        {
            if (_expired)
                return null;

            Array.Clear(_cells);
            Reset(firstPlayer);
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

    // Callers hold _sync (or are the constructor). Leaves the board and the version alone.
    private void Reset(PlayerKind firstPlayer)
    {
        _humanSymbol = firstPlayer == PlayerKind.Human ? PlayerSymbol.X : PlayerSymbol.O;
        _currentPlayer = PlayerSymbol.X;
        _status = GameStatus.InProgress;
        _aiFailure = null;
        _winningLine = [];
    }

    private PlayerSymbol SymbolOf(PlayerKind player) =>
        player == PlayerKind.Human ? _humanSymbol : GameRules.Opponent(_humanSymbol);

    private MoveError Validate(PlayerSymbol symbol, int row, int column, long? expectedVersion)
    {
        if (_expired)
            return MoveError.GameNotFound;
        if (_status != GameStatus.InProgress)
            return MoveError.GameFinished;
        if (expectedVersion is { } expected && expected != _version)
            return MoveError.StateChanged;
        if (symbol != _currentPlayer)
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
        new(Id, _version, _humanSymbol, _currentPlayer, _status, _aiFailure, _winningLine, _cells);
}

using AITicTacToe.Api.Domain;

namespace AITicTacToe.Api.Tests;

/// <summary>A clock that only moves when told to.</summary>
internal sealed class ManualClock : TimeProvider
{
    public DateTimeOffset Now { get; private set; } = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);

    public override DateTimeOffset GetUtcNow() => Now;

    public void Advance(TimeSpan by) => Now += by;
}

internal static class TestSupport
{
    public static Game NewGame(PlayerKind firstPlayer = PlayerKind.Human, TimeProvider? clock = null) =>
        new(firstPlayer, clock ?? new ManualClock());

    /// <summary>Makes the moves in order, each for whoever's turn it is, and checks every one is accepted.</summary>
    public static GameSnapshot Play(this Game game, params (int Row, int Column)[] moves)
    {
        var state = game.Snapshot();
        foreach (var (row, column) in moves)
        {
            var (error, next) = game.TryPlace(state.IsHumanTurn ? PlayerKind.Human : PlayerKind.Ai, row, column);
            Assert.True(error == MoveError.None, $"Move ({row}, {column}) was rejected: {error}");
            state = next;
        }

        return state;
    }

    /// <summary>Interleaves X's and O's moves: X, O, X, O, ...</summary>
    public static (int Row, int Column)[] Alternate((int, int)[] xMoves, (int, int)[] oMoves) =>
        xMoves.Zip(oMoves).SelectMany(pair => new[] { pair.First, pair.Second })
            .Concat(xMoves.Skip(oMoves.Length))
            .ToArray();

    /// <summary>Parses a board written as rows of <c>X</c>, <c>O</c> and <c>.</c> (empty).</summary>
    public static PlayerSymbol?[,] Board(params string[] rows)
    {
        var cells = new PlayerSymbol?[GameRules.BoardSize, GameRules.BoardSize];
        for (var row = 0; row < GameRules.BoardSize; row++)
        for (var column = 0; column < GameRules.BoardSize; column++)
        {
            cells[row, column] = rows[row][column] switch
            {
                'X' => PlayerSymbol.X,
                'O' => PlayerSymbol.O,
                _ => null
            };
        }

        return cells;
    }

    /// <summary>A snapshot of an in-progress game with the given board.</summary>
    public static GameSnapshot Snapshot(PlayerSymbol?[,] cells, PlayerSymbol currentPlayer = PlayerSymbol.X) =>
        new(Guid.NewGuid(), 0, PlayerSymbol.O, currentPlayer, GameStatus.InProgress, null, [], cells);

    /// <summary>How many cells hold a symbol.</summary>
    public static int MarkCount(this GameSnapshot state) =>
        (from row in Enumerable.Range(0, GameRules.BoardSize)
         from column in Enumerable.Range(0, GameRules.BoardSize)
         where state[row, column] is not null
         select 1).Count();

    /// <summary>
    /// A full board without five in a row anywhere (the longest line is 2), 32 X and 32 O.
    /// </summary>
    public static readonly string[] DrawnBoard =
    [
        "XXOOXXOO",
        "OOXXOOXX",
        "XXOOXXOO",
        "OOXXOOXX",
        "XXOOXXOO",
        "OOXXOOXX",
        "XXOOXXOO",
        "OOXXOOXX",
    ];

    /// <summary>The cells of <paramref name="symbol"/> on <see cref="DrawnBoard"/>, in row-major order.</summary>
    public static (int Row, int Column)[] CellsOf(char symbol, string[] board) =>
        (from row in Enumerable.Range(0, board.Length)
         from column in Enumerable.Range(0, board[row].Length)
         where board[row][column] == symbol
         select (row, column)).ToArray();
}

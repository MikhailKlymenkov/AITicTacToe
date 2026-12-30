using AITicTacToe.AiEngine;
using AITicTacToe.Domain;

namespace AITicTacToe.Training;

/// <summary>
/// The 8 symmetries of the square board (4 rotations, each optionally mirrored). A position and its move transformed
/// together are just as good a move, so each symmetry turns one experience into another valid one.
/// </summary>
public static class BoardSymmetry
{
    public const int Count = 8;

    private const int Last = GameRules.BoardSize - 1;

    // Maps[s][cell] is where the cell goes under symmetry s; symmetry 0 is the identity.
    private static readonly int[][] Maps = BuildMaps();

    public static int MapAction(int symmetry, int action) => Maps[symmetry][action];

    public static sbyte[] MapBoard(int symmetry, ReadOnlySpan<sbyte> board)
    {
        var map = Maps[symmetry];
        var result = new sbyte[BoardEncoder.CellCount];
        for (var cell = 0; cell < result.Length; cell++)
            result[map[cell]] = board[cell];

        return result;
    }

    private static int[][] BuildMaps()
    {
        Func<int, int, (int, int)>[] transforms =
        [
            (r, c) => (r, c),
            (r, c) => (c, Last - r),
            (r, c) => (Last - r, Last - c),
            (r, c) => (Last - c, r),
            (r, c) => (r, Last - c),
            (r, c) => (c, r),
            (r, c) => (Last - r, c),
            (r, c) => (Last - c, Last - r)
        ];

        return transforms
            .Select(transform => Enumerable.Range(0, BoardEncoder.CellCount)
                .Select(cell =>
                {
                    var position = BoardEncoder.ToPosition(cell);
                    var (row, column) = transform(position.Row, position.Column);
                    return BoardEncoder.ToAction(new BoardPosition(row, column));
                })
                .ToArray())
            .ToArray();
    }
}

using AITicTacToe.Domain;

namespace AITicTacToe.AiEngine;

/// <summary>
/// Converts boards into the input of <see cref="QNetwork"/>. Boards are seen from the side of the player to move, so
/// one network plays both X and O.
/// <para>
/// A <em>relative board</em> holds <see cref="CellCount"/> cells in row-major order: <c>+1</c> for the player to move,
/// <c>-1</c> for the opponent and <c>0</c> for an empty cell. Cell <c>row * BoardSize + column</c> is also the
/// index of the move to that cell (the action) in the network's output.
/// </para>
/// </summary>
public static class BoardEncoder
{
    public const int CellCount = GameRules.BoardSize * GameRules.BoardSize;

    /// <summary>Input planes: the player to move's marks, the opponent's marks, and the empty cells.</summary>
    public const int Planes = 3;

    /// <summary>Length of one encoded board: <see cref="Planes"/> × BoardSize × BoardSize floats.</summary>
    public const int InputLength = Planes * CellCount;

    public static int ToAction(BoardPosition position) => position.Row * GameRules.BoardSize + position.Column;

    public static BoardPosition ToPosition(int action) =>
        new(action / GameRules.BoardSize, action % GameRules.BoardSize);

    /// <summary>The relative board of a game, seen by the player whose turn it is.</summary>
    public static sbyte[] ToRelative(GameSnapshot game)
    {
        var board = new sbyte[CellCount];
        for (var row = 0; row < GameRules.BoardSize; row++)
        for (var column = 0; column < GameRules.BoardSize; column++)
            board[row * GameRules.BoardSize + column] = Relative(game[row, column], game.CurrentPlayer);

        return board;
    }

    /// <summary>The relative board of the given cells, seen by <paramref name="toMove"/>.</summary>
    public static sbyte[] ToRelative(PlayerSymbol?[,] cells, PlayerSymbol toMove)
    {
        var board = new sbyte[CellCount];
        for (var row = 0; row < GameRules.BoardSize; row++)
        for (var column = 0; column < GameRules.BoardSize; column++)
            board[row * GameRules.BoardSize + column] = Relative(cells[row, column], toMove);

        return board;
    }

    /// <summary>Writes the <see cref="Planes"/> one-hot planes of a relative board into <paramref name="destination"/>.</summary>
    public static void Encode(ReadOnlySpan<sbyte> relativeBoard, Span<float> destination)
    {
        if (relativeBoard.Length != CellCount)
            throw new ArgumentException($"A relative board has {CellCount} cells.", nameof(relativeBoard));
        if (destination.Length != InputLength)
            throw new ArgumentException($"An encoded board has {InputLength} values.", nameof(destination));

        destination.Clear();
        for (var cell = 0; cell < CellCount; cell++)
        {
            var plane = relativeBoard[cell] switch { 1 => 0, -1 => 1, _ => 2 };
            destination[plane * CellCount + cell] = 1f;
        }
    }

    private static sbyte Relative(PlayerSymbol? symbol, PlayerSymbol toMove) =>
        symbol is null ? (sbyte)0 : symbol == toMove ? (sbyte)1 : (sbyte)-1;
}

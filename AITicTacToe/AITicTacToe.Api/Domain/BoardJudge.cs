namespace AITicTacToe.Api.Domain;

/// <summary>Pure functions that judge a board: wins and draws. <see cref="Game"/> applies them after every move.</summary>
public static class BoardJudge
{
    /// <summary>The four line directions: horizontal, vertical, diagonal (↘) and anti-diagonal (↙).</summary>
    private static readonly (int Row, int Column)[] Directions = [(0, 1), (1, 0), (1, 1), (1, -1)];

    /// <summary>
    /// Finds a line of at least <see cref="GameRules.WinLength"/> equal symbols through the given cell, which is all a
    /// new move can complete. Returns the whole line, however long, from one end to the other; empty if there is none.
    /// </summary>
    public static IReadOnlyList<BoardPosition> FindWinningLine(PlayerSymbol?[,] cells, BoardPosition move)
    {
        if (cells[move.Row, move.Column] is not { } symbol)
            return [];

        foreach (var (dRow, dColumn) in Directions)
        {
            // Walk back to the first cell of the run, then forward to its end.
            var start = move;
            while (Holds(cells, start.Row - dRow, start.Column - dColumn, symbol))
                start = new(start.Row - dRow, start.Column - dColumn);

            var line = new List<BoardPosition>();
            for (var cell = start; Holds(cells, cell.Row, cell.Column, symbol); cell = new(cell.Row + dRow, cell.Column + dColumn))
                line.Add(cell);

            if (line.Count >= GameRules.WinLength)
                return line;
        }

        return [];
    }

    /// <summary>
    /// Whether either player can still get <see cref="GameRules.WinLength"/> in a row: some stretch of that many cells
    /// holds none of the opponent's symbols, and that player has enough moves left to fill its empty cells.
    /// When nobody can, the game is a draw, which includes a full board.
    /// </summary>
    /// <param name="nextPlayer">Who moves next; with an odd number of empty cells, that player gets one more move.</param>
    public static bool CanAnyoneStillWin(PlayerSymbol?[,] cells, PlayerSymbol nextPlayer)
    {
        var emptyCells = 0;
        foreach (var cell in cells)
        {
            if (cell is null)
                emptyCells++;
        }

        int MovesLeft(PlayerSymbol player) => player == nextPlayer ? (emptyCells + 1) / 2 : emptyCells / 2;

        for (var row = 0; row < GameRules.BoardSize; row++)
        for (var column = 0; column < GameRules.BoardSize; column++)
        foreach (var (dRow, dColumn) in Directions)
        {
            if (!GameRules.IsInBounds(row + (GameRules.WinLength - 1) * dRow, column + (GameRules.WinLength - 1) * dColumn))
                continue;

            int x = 0, o = 0, empty = 0;
            for (var i = 0; i < GameRules.WinLength; i++)
            {
                switch (cells[row + i * dRow, column + i * dColumn])
                {
                    case PlayerSymbol.X: x++; break;
                    case PlayerSymbol.O: o++; break;
                    default: empty++; break;
                }
            }

            if ((o == 0 && empty <= MovesLeft(PlayerSymbol.X)) || (x == 0 && empty <= MovesLeft(PlayerSymbol.O)))
                return true;
        }

        return false;
    }

    private static bool Holds(PlayerSymbol?[,] cells, int row, int column, PlayerSymbol symbol) =>
        GameRules.IsInBounds(row, column) && cells[row, column] == symbol;
}

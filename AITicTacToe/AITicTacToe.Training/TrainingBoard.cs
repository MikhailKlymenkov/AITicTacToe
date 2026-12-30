using AITicTacToe.AiEngine;
using AITicTacToe.Domain;

namespace AITicTacToe.Training;

public enum MoveOutcome
{
    InProgress,

    /// <summary>The player who just moved won.</summary>
    Won,

    Draw
}

/// <summary>
/// A lightweight board for self-play. It judges wins and draws with the game's own <see cref="BoardJudge"/>, so the
/// model learns exactly the rules it is played under. X always moves first.
/// </summary>
public sealed class TrainingBoard
{
    private readonly PlayerSymbol?[,] _cells = new PlayerSymbol?[GameRules.BoardSize, GameRules.BoardSize];

    public PlayerSymbol ToMove { get; private set; } = PlayerSymbol.X;

    public int MoveCount { get; private set; }

    public bool IsEmpty(int action)
    {
        var (row, column) = BoardEncoder.ToPosition(action);
        return _cells[row, column] is null;
    }

    public List<int> EmptyCells()
    {
        var empty = new List<int>(BoardEncoder.CellCount - MoveCount);
        for (var action = 0; action < BoardEncoder.CellCount; action++)
        {
            if (IsEmpty(action))
                empty.Add(action);
        }

        return empty;
    }

    /// <summary>The board seen by the player to move (see <see cref="BoardEncoder"/>).</summary>
    public sbyte[] ToRelative() => BoardEncoder.ToRelative(_cells, ToMove);

    /// <summary>Places the mark of the player to move and passes the turn.</summary>
    public MoveOutcome Play(int action)
    {
        var position = BoardEncoder.ToPosition(action);
        if (_cells[position.Row, position.Column] is not null)
            throw new InvalidOperationException($"Cell {position} is occupied.");

        _cells[position.Row, position.Column] = ToMove;
        MoveCount++;

        if (BoardJudge.FindWinningLine(_cells, position).Count > 0)
            return MoveOutcome.Won;

        ToMove = GameRules.Opponent(ToMove);
        return BoardJudge.CanAnyoneStillWin(_cells, ToMove) ? MoveOutcome.InProgress : MoveOutcome.Draw;
    }

    /// <summary>Whether <paramref name="player"/> would complete a winning line by playing the empty cell.</summary>
    public bool WouldWin(int action, PlayerSymbol player)
    {
        var position = BoardEncoder.ToPosition(action);
        _cells[position.Row, position.Column] = player;
        var wins = BoardJudge.FindWinningLine(_cells, position).Count > 0;
        _cells[position.Row, position.Column] = null;
        return wins;
    }

    /// <summary>Whether a cell touches a mark, including diagonally.</summary>
    public bool HasNeighbour(int action)
    {
        var (row, column) = BoardEncoder.ToPosition(action);
        for (var dRow = -1; dRow <= 1; dRow++)
        for (var dColumn = -1; dColumn <= 1; dColumn++)
        {
            if ((dRow != 0 || dColumn != 0)
                && GameRules.IsInBounds(row + dRow, column + dColumn)
                && _cells[row + dRow, column + dColumn] is not null)
                return true;
        }

        return false;
    }
}

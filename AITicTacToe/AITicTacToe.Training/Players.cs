using AITicTacToe.AiEngine;
using AITicTacToe.Domain;

namespace AITicTacToe.Training;

/// <summary>Picks a move for whoever is to move on a board that still has empty cells.</summary>
public interface IPlayer
{
    int ChooseAction(TrainingBoard board);
}

/// <summary>The model as the app plays it: always the empty cell with the highest Q-value.</summary>
public sealed class GreedyModelPlayer(QNetwork network) : IPlayer
{
    public int ChooseAction(TrainingBoard board) =>
        network.SelectBestAction(board.ToRelative()) ?? throw new InvalidOperationException("The board is full.");
}

/// <summary>Benchmark: any empty cell.</summary>
public sealed class RandomPlayer(Random random) : IPlayer
{
    public int ChooseAction(TrainingBoard board)
    {
        var empty = board.EmptyCells();
        return empty[random.Next(empty.Count)];
    }
}

/// <summary>
/// Benchmark that sees one move ahead: completes its own five if it can, otherwise blocks the opponent's, otherwise
/// plays next to a mark already on the board.
/// </summary>
public sealed class TacticalPlayer(Random random) : IPlayer
{
    public int ChooseAction(TrainingBoard board)
    {
        var empty = board.EmptyCells();
        var me = board.ToMove;
        var opponent = GameRules.Opponent(me);

        foreach (var action in empty)
        {
            if (board.WouldWin(action, me))
                return action;
        }

        foreach (var action in empty)
        {
            if (board.WouldWin(action, opponent))
                return action;
        }

        var nearby = empty.Where(board.HasNeighbour).ToList();
        var candidates = nearby.Count > 0 ? nearby : empty;
        return candidates[random.Next(candidates.Count)];
    }
}

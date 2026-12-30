namespace AITicTacToe.Training;

public readonly record struct EvaluationResult(int Wins, int Draws, int Losses)
{
    public int Games => Wins + Draws + Losses;

    public override string ToString() =>
        $"won {Percent(Wins)}, drew {Percent(Draws)}, lost {Percent(Losses)} of {Games}";

    private string Percent(int count) => $"{100.0 * count / Games:0}%";
}

/// <summary>Plays the model against a benchmark opponent, alternating who moves first.</summary>
public static class Evaluator
{
    public static EvaluationResult Play(IPlayer model, IPlayer opponent, int games)
    {
        int wins = 0, draws = 0, losses = 0;
        for (var game = 0; game < games; game++)
        {
            var modelMovesFirst = game % 2 == 0;
            var board = new TrainingBoard();
            while (true)
            {
                var modelToMove = (board.MoveCount % 2 == 0) == modelMovesFirst;
                var outcome = board.Play((modelToMove ? model : opponent).ChooseAction(board));
                if (outcome == MoveOutcome.InProgress)
                    continue;

                if (outcome == MoveOutcome.Draw)
                    draws++;
                else if (modelToMove)
                    wins++;
                else
                    losses++;
                break;
            }
        }

        return new EvaluationResult(wins, draws, losses);
    }
}

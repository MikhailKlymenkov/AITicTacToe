using AITicTacToe.Api.Domain;

namespace AITicTacToe.Api.Ai;

/// <summary>
/// TEMPORARY stub for testing the gameplay flow until the real AI Engine arrives; delete it together with its
/// registration in Program.cs. Picks the empty cell closest to the centre of the board (first in row-major order
/// on a tie), ignoring threats and winning chances.
/// </summary>
public sealed class CenterSeekingAiEngine : IAiEngine
{
    public Task<BoardPosition?> SelectMoveAsync(GameSnapshot game, CancellationToken cancellationToken)
    {
        BoardPosition? best = null;
        var bestDistance = int.MaxValue;

        for (var row = 0; row < GameRules.BoardSize; row++)
        for (var column = 0; column < GameRules.BoardSize; column++)
        {
            if (game[row, column] is not null)
                continue;

            var distance = SquaredDistanceToCenter(row, column);
            if (distance < bestDistance)
            {
                best = new BoardPosition(row, column);
                bestDistance = distance;
            }
        }

        return Task.FromResult(best);
    }

    // In doubled coordinates the centre (BoardSize - 1) / 2 is a whole number, so no floating point is needed.
    private static int SquaredDistanceToCenter(int row, int column)
    {
        var dRow = 2 * row - (GameRules.BoardSize - 1);
        var dColumn = 2 * column - (GameRules.BoardSize - 1);
        return dRow * dRow + dColumn * dColumn;
    }
}

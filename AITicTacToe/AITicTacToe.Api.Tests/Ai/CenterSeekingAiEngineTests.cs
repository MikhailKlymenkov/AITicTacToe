using AITicTacToe.Api.Ai;
using AITicTacToe.Api.Domain;
using static AITicTacToe.Api.Tests.TestSupport;

namespace AITicTacToe.Api.Tests.Ai;

public class CenterSeekingAiEngineTests
{
    private readonly CenterSeekingAiEngine _engine = new();

    private BoardPosition? Select(PlayerSymbol?[,] cells) =>
        _engine.SelectMoveAsync(Snapshot(cells), CancellationToken.None).GetAwaiter().GetResult();

    [Fact]
    public void On_an_empty_board_it_takes_a_centre_cell()
    {
        // The four cells around the centre are equally close; the first in row-major order wins the tie.
        Assert.Equal(new BoardPosition(3, 3), Select(new PlayerSymbol?[GameRules.BoardSize, GameRules.BoardSize]));
    }

    [Fact]
    public void It_takes_another_centre_cell_when_one_is_occupied()
    {
        var cells = Board(
            "........",
            "........",
            "........",
            "...X....",
            "........",
            "........",
            "........",
            "........");

        Assert.Equal(new BoardPosition(3, 4), Select(cells));
    }

    [Fact]
    public void When_the_centre_is_taken_it_takes_the_next_closest_cell()
    {
        var cells = Board(
            "........",
            "........",
            "........",
            "...XO...",
            "...OX...",
            "........",
            "........",
            "........");

        Assert.Equal(new BoardPosition(2, 3), Select(cells));
    }

    [Fact]
    public void It_takes_the_available_cell_closest_to_the_centre_wherever_that_is()
    {
        // Only (0, 0) and (7, 6) are free; (7, 6) is closer to the centre.
        var cells = Board(
            ".XOOXXOO",
            "OOXXOOXX",
            "XXOOXXOO",
            "OOXXOOXX",
            "XXOOXXOO",
            "OOXXOOXX",
            "XXOOXXOO",
            "OOXXOO.X");

        Assert.Equal(new BoardPosition(7, 6), Select(cells));
    }

    [Fact]
    public void On_a_full_board_it_has_no_move()
    {
        Assert.Null(Select(Board(DrawnBoard)));
    }

    [Fact]
    public void It_only_ever_picks_empty_cells_moving_outwards_from_the_centre()
    {
        var cells = new PlayerSymbol?[GameRules.BoardSize, GameRules.BoardSize];
        var previousDistance = -1.0;

        for (var move = 0; move < GameRules.BoardSize * GameRules.BoardSize; move++)
        {
            var position = Select(cells);
            Assert.NotNull(position);
            var (row, column) = position.Value;
            Assert.Null(cells[row, column]);

            var distance = Math.Pow(row - 3.5, 2) + Math.Pow(column - 3.5, 2);
            Assert.True(distance >= previousDistance, $"({row}, {column}) is closer to the centre than an earlier pick.");
            previousDistance = distance;

            cells[row, column] = move % 2 == 0 ? PlayerSymbol.X : PlayerSymbol.O;
        }

        Assert.Null(Select(cells));
    }
}

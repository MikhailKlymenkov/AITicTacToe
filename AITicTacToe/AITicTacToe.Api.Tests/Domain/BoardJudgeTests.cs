using AITicTacToe.Api.Domain;
using static AITicTacToe.Api.Tests.TestSupport;

namespace AITicTacToe.Api.Tests.Domain;

public class BoardJudgeTests
{
    [Fact]
    public void A_full_board_without_five_in_a_row_cannot_be_won()
    {
        var cells = Board(DrawnBoard);

        Assert.False(BoardJudge.CanAnyoneStillWin(cells, PlayerSymbol.X));
        for (var row = 0; row < GameRules.BoardSize; row++)
        for (var column = 0; column < GameRules.BoardSize; column++)
            Assert.Empty(BoardJudge.FindWinningLine(cells, new BoardPosition(row, column)));
    }

    [Fact]
    public void An_empty_board_can_be_won()
    {
        Assert.True(BoardJudge.CanAnyoneStillWin(new PlayerSymbol?[GameRules.BoardSize, GameRules.BoardSize], PlayerSymbol.X));
    }

    [Fact]
    public void A_line_free_of_the_opponent_is_not_enough_if_its_player_has_too_few_moves_left()
    {
        // Five empty cells, X to move: X gets 3 more moves, O gets 2. The only line free of O
        // (row 0, columns 1-5) still needs 4 X, so nobody can win any more.
        var cells = Board(
            ".....XOO",
            "OOXXOOXX",
            "XXOOXXOO",
            "OOXXOOXX",
            "XXOOXXOO",
            "OOXXOOXX",
            "XXOOXXOO",
            "OOXXOOXX");

        Assert.False(BoardJudge.CanAnyoneStillWin(cells, PlayerSymbol.X));
    }

    [Fact]
    public void A_line_free_of_the_opponent_that_the_player_can_still_fill_can_be_won()
    {
        // As above, but with X at (0, 1) and (0, 2): three empty cells, X to move gets 2 more moves,
        // and the line in row 0, columns 1-5 needs only 2 more X.
        var cells = Board(
            ".XX..XOO",
            "OOXXOOXX",
            "XXOOXXOO",
            "OOXXOOXX",
            "XXOOXXOO",
            "OOXXOOXX",
            "XXOOXXOO",
            "OOXXOOXX");

        Assert.True(BoardJudge.CanAnyoneStillWin(cells, PlayerSymbol.X));
    }

    [Fact]
    public void An_empty_cell_is_not_part_of_a_winning_line()
    {
        Assert.Empty(BoardJudge.FindWinningLine(new PlayerSymbol?[GameRules.BoardSize, GameRules.BoardSize], new(0, 0)));
    }
}

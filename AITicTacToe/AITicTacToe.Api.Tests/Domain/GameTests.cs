using AITicTacToe.Api.Domain;
using static AITicTacToe.Api.Tests.TestSupport;

namespace AITicTacToe.Api.Tests.Domain;

public class GameTests
{
    // --- Initial state and starting player ---

    [Fact]
    public void A_new_game_starts_empty_with_X_to_move()
    {
        var state = NewGame().Snapshot();

        Assert.Equal(GameStatus.InProgress, state.Status);
        Assert.Equal(PlayerSymbol.X, state.CurrentPlayer);
        Assert.Equal(0, state.MarkCount());
        Assert.Equal(0, state.Version);
        Assert.Null(state.AiFailure);
        Assert.Empty(state.WinningLine);
        for (var row = 0; row < GameRules.BoardSize; row++)
        for (var column = 0; column < GameRules.BoardSize; column++)
            Assert.Null(state[row, column]);
    }

    [Fact]
    public void When_the_human_starts_the_human_plays_X_and_moves_first()
    {
        var state = NewGame(PlayerKind.Human).Snapshot();

        Assert.Equal(PlayerSymbol.X, state.HumanSymbol);
        Assert.Equal(PlayerSymbol.O, state.AiSymbol);
        Assert.True(state.IsHumanTurn);
    }

    [Fact]
    public void When_the_AI_starts_the_AI_plays_X_and_moves_first()
    {
        var state = NewGame(PlayerKind.Ai).Snapshot();

        Assert.Equal(PlayerSymbol.X, state.AiSymbol);
        Assert.Equal(PlayerSymbol.O, state.HumanSymbol);
        Assert.False(state.IsHumanTurn);
    }

    [Fact]
    public void The_AI_can_open_a_game_it_starts()
    {
        var (error, state) = NewGame(PlayerKind.Ai).TryPlace(PlayerKind.Ai, 3, 3);

        Assert.Equal(MoveError.None, error);
        Assert.Equal(PlayerSymbol.X, state[3, 3]);
        Assert.True(state.IsHumanTurn);
    }

    // --- Moves ---

    [Fact]
    public void A_valid_move_places_the_movers_symbol_and_counts()
    {
        var (error, state) = NewGame().TryPlace(PlayerKind.Human, 2, 5);

        Assert.Equal(MoveError.None, error);
        Assert.Equal(PlayerSymbol.X, state[2, 5]);
        Assert.Equal(1, state.MarkCount());
        Assert.Equal(1, state.Version);
        Assert.Equal(GameStatus.InProgress, state.Status);
    }

    [Fact]
    public void A_move_to_an_occupied_cell_is_rejected_and_changes_nothing()
    {
        var game = NewGame();
        var before = game.Play((0, 0));

        var (error, state) = game.TryPlace(PlayerKind.Ai, 0, 0);

        Assert.Equal(MoveError.CellOccupied, error);
        Assert.Equal(PlayerSymbol.X, state[0, 0]);
        Assert.Equal(before.Version, state.Version);
        Assert.Equal(PlayerSymbol.O, state.CurrentPlayer);
    }

    [Theory]
    [InlineData(-1, 0)]
    [InlineData(0, -1)]
    [InlineData(8, 0)]
    [InlineData(0, 8)]
    public void A_move_outside_the_board_is_rejected(int row, int column)
    {
        var (error, state) = NewGame().TryPlace(PlayerKind.Human, row, column);

        Assert.Equal(MoveError.OutOfBounds, error);
        Assert.Equal(0, state.Version);
    }

    [Fact]
    public void A_move_out_of_turn_is_rejected()
    {
        var game = NewGame(PlayerKind.Human);

        var (aiFirst, _) = game.TryPlace(PlayerKind.Ai, 0, 0);
        game.Play((0, 0));
        var (humanTwice, state) = game.TryPlace(PlayerKind.Human, 1, 1);

        Assert.Equal(MoveError.NotYourTurn, aiFirst);
        Assert.Equal(MoveError.NotYourTurn, humanTwice);
        Assert.Null(state[1, 1]);
    }

    [Fact]
    public void A_move_based_on_an_outdated_state_is_rejected()
    {
        var game = NewGame();
        game.Play((0, 0));

        var (error, _) = game.TryPlace(PlayerKind.Ai, 1, 1, expectedVersion: 0);

        Assert.Equal(MoveError.StateChanged, error);
    }

    [Fact]
    public void Turns_alternate_between_the_players()
    {
        var game = NewGame(PlayerKind.Human);

        Assert.Equal(PlayerSymbol.X, game.Snapshot().CurrentPlayer);
        Assert.Equal(PlayerSymbol.O, game.Play((0, 0)).CurrentPlayer);
        Assert.Equal(PlayerSymbol.X, game.Play((1, 1)).CurrentPlayer);

        var state = game.Snapshot();
        Assert.Equal(PlayerSymbol.X, state[0, 0]);
        Assert.Equal(PlayerSymbol.O, state[1, 1]);
    }

    // --- Wins ---

    [Fact]
    public void Five_in_a_row_horizontally_wins()
    {
        var state = NewGame().Play(Alternate(
            [(2, 1), (2, 2), (2, 3), (2, 4), (2, 5)],
            [(7, 0), (7, 1), (7, 2), (7, 3)]));

        Assert.Equal(GameStatus.XWon, state.Status);
        Assert.Equal([new(2, 1), new(2, 2), new(2, 3), new(2, 4), new(2, 5)], state.WinningLine);
    }

    [Fact]
    public void Five_in_a_column_wins()
    {
        // Placed out of order, so the winning move lands in the middle of the line.
        var state = NewGame().Play(Alternate(
            [(0, 6), (1, 6), (3, 6), (4, 6), (2, 6)],
            [(0, 0), (1, 0), (2, 0), (3, 0)]));

        Assert.Equal(GameStatus.XWon, state.Status);
        Assert.Equal([new(0, 6), new(1, 6), new(2, 6), new(3, 6), new(4, 6)], state.WinningLine);
    }

    [Fact]
    public void Five_on_a_diagonal_from_top_left_to_bottom_right_wins()
    {
        var state = NewGame().Play(Alternate(
            [(3, 3), (4, 4), (5, 5), (6, 6), (7, 7)],
            [(0, 7), (1, 7), (2, 7), (3, 7)]));

        Assert.Equal(GameStatus.XWon, state.Status);
        Assert.Equal([new(3, 3), new(4, 4), new(5, 5), new(6, 6), new(7, 7)], state.WinningLine);
    }

    [Fact]
    public void Five_on_a_diagonal_from_top_right_to_bottom_left_wins_for_O()
    {
        var state = NewGame().Play(Alternate(
            [(7, 0), (7, 1), (7, 2), (7, 3), (5, 7)],
            [(0, 4), (1, 3), (2, 2), (3, 1), (4, 0)]));

        Assert.Equal(GameStatus.OWon, state.Status);
        Assert.Equal([new(0, 4), new(1, 3), new(2, 2), new(3, 1), new(4, 0)], state.WinningLine);
    }

    [Fact]
    public void More_than_five_in_a_row_wins_and_the_whole_line_is_reported()
    {
        // X builds two separate runs and then joins them into one line of six.
        var state = NewGame().Play(Alternate(
            [(5, 0), (5, 1), (5, 2), (5, 4), (5, 5), (5, 3)],
            [(0, 0), (0, 1), (0, 2), (0, 4), (0, 5)]));

        Assert.Equal(GameStatus.XWon, state.Status);
        Assert.Equal(6, state.WinningLine.Count);
        Assert.Equal(new BoardPosition(5, 0), state.WinningLine[0]);
        Assert.Equal(new BoardPosition(5, 5), state.WinningLine[^1]);
    }

    [Fact]
    public void Four_in_a_row_does_not_win()
    {
        var state = NewGame().Play(Alternate(
            [(0, 0), (0, 1), (0, 2), (0, 3)],
            [(7, 7), (6, 6), (5, 5), (3, 3)]));

        Assert.Equal(GameStatus.InProgress, state.Status);
        Assert.Empty(state.WinningLine);
    }

    [Fact]
    public void A_line_broken_by_the_opponent_does_not_win()
    {
        // X X X O X X: five X in the row, but not consecutive.
        var state = NewGame().Play(Alternate(
            [(1, 0), (1, 1), (1, 2), (1, 4), (1, 5)],
            [(1, 3), (7, 7), (6, 6), (5, 5), (4, 4)]));

        Assert.Equal(GameStatus.InProgress, state.Status);
    }

    // --- Draws ---

    [Fact]
    public void The_game_is_a_draw_before_the_board_is_full_once_nobody_can_get_five_in_a_row()
    {
        var game = NewGame();

        GameSnapshot state = game.Snapshot();
        foreach (var (row, column) in Alternate(CellsOf('X', DrawnBoard), CellsOf('O', DrawnBoard)))
        {
            state = game.Play((row, column));
            if (state.Status != GameStatus.InProgress)
                break;
        }

        Assert.Equal(GameStatus.Draw, state.Status);
        Assert.Empty(state.WinningLine);
        Assert.InRange(state.MarkCount(), 1, GameRules.BoardSize * GameRules.BoardSize - 1);
    }

    // --- After the end ---

    [Fact]
    public void No_move_is_accepted_after_a_win()
    {
        var game = NewGame();
        var won = game.Play(Alternate(
            [(0, 0), (0, 1), (0, 2), (0, 3), (0, 4)],
            [(7, 0), (7, 1), (7, 2), (7, 3)]));

        var (aiMove, state) = game.TryPlace(PlayerKind.Ai, 4, 4);
        var (humanMove, _) = game.TryPlace(PlayerKind.Human, 5, 5);

        Assert.Equal(MoveError.GameFinished, aiMove);
        Assert.Equal(MoveError.GameFinished, humanMove);
        Assert.Equal(won.Version, state.Version);
        Assert.Null(state[4, 4]);
    }

    [Fact]
    public void No_move_is_accepted_after_a_draw()
    {
        var game = NewGame();
        var state = game.Snapshot();
        var moves = Alternate(CellsOf('X', DrawnBoard), CellsOf('O', DrawnBoard));
        var played = 0;
        while (state.Status == GameStatus.InProgress)
            state = game.Play(moves[played++]);

        var (row, column) = moves[played];
        var (error, _) = game.TryPlace(state.IsHumanTurn ? PlayerKind.Human : PlayerKind.Ai, row, column);

        Assert.Equal(MoveError.GameFinished, error);
    }

    [Fact]
    public void An_aborted_game_accepts_no_more_moves()
    {
        var game = NewGame();
        var before = game.Play((0, 0));
        Assert.NotNull(game.AbortOnAiFailure(AiMoveFailureReason.NoMove, before.Version));

        var (error, state) = game.TryPlace(PlayerKind.Ai, 1, 1);

        Assert.Equal(MoveError.GameFinished, error);
        Assert.Equal(GameStatus.Aborted, state.Status);
        Assert.Equal(AiMoveFailureReason.NoMove, state.AiFailure);
    }

    // --- Restart ---

    [Fact]
    public void Restarting_clears_the_board_and_starts_a_new_round()
    {
        var game = NewGame();
        var won = game.Play(Alternate(
            [(0, 0), (0, 1), (0, 2), (0, 3), (0, 4)],
            [(7, 0), (7, 1), (7, 2), (7, 3)]));

        var state = game.Restart(PlayerKind.Human)!;

        Assert.Equal(game.Id, state.Id);
        Assert.Equal(GameStatus.InProgress, state.Status);
        Assert.Equal(PlayerSymbol.X, state.CurrentPlayer);
        Assert.Equal(0, state.MarkCount());
        Assert.Empty(state.WinningLine);
        Assert.Null(state[0, 0]);
        Assert.True(state.Version > won.Version, "The version must keep increasing so clients see the new round.");
        Assert.Equal(MoveError.None, game.TryPlace(PlayerKind.Human, 0, 0).Error);
    }

    [Fact]
    public void Restarting_can_change_who_moves_first()
    {
        var game = NewGame(PlayerKind.Human);
        game.Play((0, 0));

        var state = game.Restart(PlayerKind.Ai)!;

        Assert.Equal(PlayerSymbol.X, state.AiSymbol);
        Assert.False(state.IsHumanTurn);
        Assert.Equal(MoveError.NotYourTurn, game.TryPlace(PlayerKind.Human, 0, 0).Error);
        Assert.Equal(MoveError.None, game.TryPlace(PlayerKind.Ai, 0, 0).Error);
    }

    [Fact]
    public void Restarting_clears_an_AI_failure()
    {
        var game = NewGame();
        var before = game.Play((0, 0));
        game.AbortOnAiFailure(AiMoveFailureReason.Error, before.Version);

        var state = game.Restart(PlayerKind.Human)!;

        Assert.Equal(GameStatus.InProgress, state.Status);
        Assert.Null(state.AiFailure);
    }

    [Fact]
    public void An_AI_move_worked_out_before_a_restart_is_rejected()
    {
        var game = NewGame(PlayerKind.Ai);
        var seenByAi = game.Snapshot();

        game.Restart(PlayerKind.Ai);
        var (error, state) = game.TryPlace(PlayerKind.Ai, 3, 3, expectedVersion: seenByAi.Version);

        Assert.Equal(MoveError.StateChanged, error);
        Assert.Null(state[3, 3]);
    }

    // --- Expiry ---

    [Fact]
    public void A_game_expires_only_when_idle_and_then_rejects_moves()
    {
        var clock = new ManualClock();
        var game = NewGame(clock: clock);
        clock.Advance(TimeSpan.FromHours(1));
        game.Play((0, 0));

        Assert.False(game.TryExpire(clock.Now - TimeSpan.FromHours(2)));
        Assert.True(game.TryExpire(clock.Now));
        Assert.Equal(MoveError.GameNotFound, game.TryPlace(PlayerKind.Ai, 1, 1).Error);
        Assert.Null(game.Restart(PlayerKind.Human));
    }
}

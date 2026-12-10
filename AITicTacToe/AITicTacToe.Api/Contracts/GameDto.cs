using AITicTacToe.Api.Domain;

namespace AITicTacToe.Api.Contracts;

/// <param name="Version">Increases with every change; clients keep the state with the highest version.</param>
/// <param name="AiFailure">Why the AI could not take its turn; set only when <paramref name="Status"/> is Aborted.</param>
/// <param name="Players">Ordered by turn: the X player first.</param>
/// <param name="WinningLine">The cells of the winning line (five or more) once X or O won; otherwise empty.</param>
/// <param name="Cells">Row-major 8×8 grid; each cell is <c>null</c> (empty), <c>"X"</c> or <c>"O"</c>.</param>
public sealed record GameDto(
    Guid Id,
    long Version,
    GameStatus Status,
    PlayerSymbol CurrentPlayer,
    AiMoveFailureReason? AiFailure,
    IReadOnlyList<PlayerDto> Players,
    IReadOnlyList<BoardPosition> WinningLine,
    PlayerSymbol?[][] Cells)
{
    public static GameDto From(GameSnapshot game)
    {
        var human = new PlayerDto(game.HumanSymbol, "You", PlayerKind.Human);
        var ai = new PlayerDto(game.AiSymbol, "AI", PlayerKind.Ai);
        PlayerDto[] players = game.HumanSymbol == PlayerSymbol.X ? [human, ai] : [ai, human];

        var cells = new PlayerSymbol?[GameRules.BoardSize][];
        for (var row = 0; row < GameRules.BoardSize; row++)
        {
            cells[row] = new PlayerSymbol?[GameRules.BoardSize];
            for (var column = 0; column < GameRules.BoardSize; column++)
                cells[row][column] = game[row, column];
        }

        return new GameDto(game.Id, game.Version, game.Status, game.CurrentPlayer, game.AiFailure, players, game.WinningLine, cells);
    }
}

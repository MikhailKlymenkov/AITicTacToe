namespace AITicTacToe.Api.Domain;

/// <summary>Fixed rules of this Tic Tac Toe variant. They are not configurable.</summary>
public static class GameRules
{
    public const int BoardSize = 8;

    /// <summary>Symbols in a row needed to win; for the win detection of a later phase.</summary>
    public const int WinLength = 5;

    public static bool IsInBounds(int row, int column) =>
        row >= 0 && row < BoardSize && column >= 0 && column < BoardSize;

    public static PlayerSymbol Opponent(PlayerSymbol symbol) =>
        symbol == PlayerSymbol.X ? PlayerSymbol.O : PlayerSymbol.X;
}

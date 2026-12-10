using AITicTacToe.Domain;

namespace AITicTacToe.Api.Tests;

/// <summary>A clock that only moves when told to.</summary>
internal sealed class ManualClock : TimeProvider
{
    public DateTimeOffset Now { get; private set; } = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);

    public override DateTimeOffset GetUtcNow() => Now;

    public void Advance(TimeSpan by) => Now += by;
}

internal static class TestSupport
{
    /// <summary>How many cells hold a symbol.</summary>
    public static int MarkCount(this GameSnapshot state) =>
        (from row in Enumerable.Range(0, GameRules.BoardSize)
         from column in Enumerable.Range(0, GameRules.BoardSize)
         where state[row, column] is not null
         select 1).Count();
}

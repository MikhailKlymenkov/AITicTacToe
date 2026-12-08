namespace AITicTacToe.Api.Services;

/// <summary>Settings from the <c>Games</c> configuration section.</summary>
public sealed class GameOptions
{
    public const string Section = "Games";

    /// <summary>A game with no change for this long is removed, and its clients are told it expired.</summary>
    public TimeSpan IdleTimeout { get; set; } = TimeSpan.FromHours(24);

    /// <summary>How often to look for expired games, so a game may outlive its idle timeout by up to this much.</summary>
    public TimeSpan CleanupInterval { get; set; } = TimeSpan.FromHours(1);
}

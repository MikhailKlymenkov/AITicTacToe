using AITicTacToe.Api.Contracts;

namespace AITicTacToe.Api.Hubs;

/// <summary>Messages the server pushes to clients over <see cref="GameHub"/>.</summary>
public interface IGameClient
{
    Task GameUpdated(GameDto game);

    /// <summary>The game was removed after a long time without a move; it can no longer be played.</summary>
    Task GameExpired(Guid gameId);
}

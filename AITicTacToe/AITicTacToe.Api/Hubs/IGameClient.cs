using AITicTacToe.Api.Contracts;

namespace AITicTacToe.Api.Hubs;

/// <summary>Messages the server pushes to clients over <see cref="GameHub"/>.</summary>
public interface IGameClient
{
    Task GameUpdated(GameDto game);
}

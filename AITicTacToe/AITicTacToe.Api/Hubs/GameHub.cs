using AITicTacToe.Api.Contracts;
using AITicTacToe.Api.Services;
using Microsoft.AspNetCore.SignalR;

namespace AITicTacToe.Api.Hubs;

/// <summary>
/// Push channel for game state changes the client did not request itself, such as AI moves.
/// A client calls <see cref="JoinGame"/> to subscribe to one game.
/// </summary>
public sealed class GameHub(IGameService games) : Hub<IGameClient>
{
    public const string Path = "/hubs/game";

    public static string GroupName(Guid gameId) => $"game-{gameId}";

    /// <summary>
    /// Subscribes the caller to a game and returns its current state, or <c>null</c> if the game does not exist.
    /// The snapshot is taken after subscribing, so no update made in between is missed.
    /// </summary>
    public async Task<GameDto?> JoinGame(Guid gameId)
    {
        if (games.GetGame(gameId) is null)
            return null;

        await Groups.AddToGroupAsync(Context.ConnectionId, GroupName(gameId));
        return GameDto.From(games.GetGame(gameId)!);
    }

    public Task LeaveGame(Guid gameId) => Groups.RemoveFromGroupAsync(Context.ConnectionId, GroupName(gameId));

    /// <summary>
    /// Retries a failed AI turn. Subscribers receive the cleared state now and the outcome of the retry later,
    /// both as <see cref="IGameClient.GameUpdated"/>.
    /// </summary>
    public async Task RequestAiMove(Guid gameId)
    {
        if (games.RetryAiTurn(gameId) is { } state)
            await Clients.Group(GroupName(gameId)).GameUpdated(GameDto.From(state));
    }
}

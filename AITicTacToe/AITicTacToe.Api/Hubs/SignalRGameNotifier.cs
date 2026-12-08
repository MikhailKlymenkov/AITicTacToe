using AITicTacToe.Api.Contracts;
using AITicTacToe.Api.Domain;
using AITicTacToe.Api.Services;
using Microsoft.AspNetCore.SignalR;

namespace AITicTacToe.Api.Hubs;

public sealed class SignalRGameNotifier(IHubContext<GameHub, IGameClient> hub) : IGameNotifier
{
    public Task GameUpdatedAsync(GameSnapshot game, CancellationToken cancellationToken) =>
        hub.Clients.Group(GameHub.GroupName(game.Id)).GameUpdated(GameDto.From(game));

    public Task GameExpiredAsync(Guid gameId, CancellationToken cancellationToken) =>
        hub.Clients.Group(GameHub.GroupName(gameId)).GameExpired(gameId);
}

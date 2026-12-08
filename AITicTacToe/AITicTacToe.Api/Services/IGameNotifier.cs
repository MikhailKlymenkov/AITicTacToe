using AITicTacToe.Api.Domain;

namespace AITicTacToe.Api.Services;

/// <summary>Pushes game changes that did not come from the client's own request (e.g. AI moves).</summary>
public interface IGameNotifier
{
    Task GameUpdatedAsync(GameSnapshot game, CancellationToken cancellationToken);

    /// <summary>Tells the game's clients it was removed for inactivity (see <see cref="GameOptions.IdleTimeout"/>).</summary>
    Task GameExpiredAsync(Guid gameId, CancellationToken cancellationToken);
}

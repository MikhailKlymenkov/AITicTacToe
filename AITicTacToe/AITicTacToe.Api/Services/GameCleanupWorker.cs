using Microsoft.Extensions.Options;

namespace AITicTacToe.Api.Services;

/// <summary>
/// Periodically removes games idle for longer than <see cref="GameOptions.IdleTimeout"/> and tells their clients,
/// so abandoned games do not pile up in memory.
/// </summary>
public sealed class GameCleanupWorker(
    IGameService games,
    IGameNotifier notifier,
    IOptions<GameOptions> options,
    TimeProvider clock,
    ILogger<GameCleanupWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var settings = options.Value;
        using var timer = new PeriodicTimer(settings.CleanupInterval, clock);

        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            var expired = games.RemoveIdleGames(clock.GetUtcNow() - settings.IdleTimeout);
            if (expired.Count == 0)
                continue;

            logger.LogInformation("Removed {Count} game(s) idle for more than {IdleTimeout}", expired.Count, settings.IdleTimeout);
            foreach (var gameId in expired)
            {
                try
                {
                    await notifier.GameExpiredAsync(gameId, stoppingToken);
                }
                catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
                {
                    // The game is gone either way; a client that missed this finds out on its next request.
                    logger.LogWarning(ex, "Notifying the clients of expired game {GameId} failed", gameId);
                }
            }
        }
    }
}

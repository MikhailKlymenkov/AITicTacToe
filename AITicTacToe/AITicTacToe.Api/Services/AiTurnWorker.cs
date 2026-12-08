namespace AITicTacToe.Api.Services;

/// <summary>Plays queued AI turns one at a time and pushes each resulting game state to its clients.</summary>
public sealed class AiTurnWorker(
    AiTurnQueue queue,
    IGameService games,
    IGameNotifier notifier,
    ILogger<AiTurnWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var gameId in queue.Reader.ReadAllAsync(stoppingToken))
        {
            try
            {
                var game = await games.PlayAiTurnAsync(gameId, stoppingToken);
                if (game is not null)
                    await notifier.GameUpdatedAsync(game, stoppingToken);
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                // Engine failures are handled by the game service; this covers unexpected errors such as a failed push.
                logger.LogError(ex, "Processing the AI turn for game {GameId} failed", gameId);
            }
        }
    }
}

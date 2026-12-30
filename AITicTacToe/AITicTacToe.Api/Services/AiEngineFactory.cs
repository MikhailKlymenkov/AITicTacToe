using AITicTacToe.AiEngine;
using Microsoft.Extensions.Options;

namespace AITicTacToe.Api.Services;

/// <summary>Creates the AI Engine from the configured model when the app starts.</summary>
public static class AiEngineFactory
{
    public static IAiEngine Create(IServiceProvider services)
    {
        var options = services.GetRequiredService<IOptions<AiEngineOptions>>().Value;
        var environment = services.GetRequiredService<IHostEnvironment>();
        var logger = services.GetRequiredService<ILogger<DqnAiEngine>>();

        var path = Path.GetFullPath(options.ModelPath, environment.ContentRootPath);
        if (!File.Exists(path))
        {
            // Keep the game playable: an untrained network still makes legal moves, just poor ones.
            logger.LogWarning(
                "No trained model at {ModelPath}; the AI plays with an untrained network. Train one with " +
                "AITicTacToe.Training or set {Setting}.", path, $"{AiEngineOptions.Section}:{nameof(AiEngineOptions.ModelPath)}");
            return new DqnAiEngine(new QNetwork());
        }

        // A file that is not a model fails startup rather than silently playing with random weights.
        var engine = new DqnAiEngine(QNetwork.Load(path));
        logger.LogInformation("AI Engine loaded the model {ModelPath}", path);
        return engine;
    }
}

using AITicTacToe.AiEngine;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace AITicTacToe.Api.Services;

/// <summary>
/// Healthy once the AI Engine exists. Taking it as a dependency makes sure the model has been loaded, so a healthy
/// answer means the API is ready to play; the frontend waits for it before offering to start a game.
/// </summary>
public sealed class AiEngineHealthCheck(IAiEngine engine) : IHealthCheck
{
    public Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default) =>
        Task.FromResult(HealthCheckResult.Healthy($"AI Engine: {engine.GetType().Name}"));
}

using System.Text.Json.Serialization;
using AITicTacToe.AiEngine;
using AITicTacToe.Api.Hubs;
using AITicTacToe.Api.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddControllers()
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services
    .AddSignalR()
    .AddJsonProtocol(options => options.PayloadSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddOpenApi();
builder.Services.AddSingleton(TimeProvider.System);

builder.Services.AddOptions<GameOptions>()
    .BindConfiguration(GameOptions.Section)
    .Validate(o => o.IdleTimeout > TimeSpan.Zero && o.CleanupInterval > TimeSpan.Zero,
        $"{GameOptions.Section}:IdleTimeout and {GameOptions.Section}:CleanupInterval must be positive.")
    .ValidateOnStart();

// The CNN + DQN AI Engine, playing the trained model from AiEngine:ModelPath.
builder.Services.AddOptions<AiEngineOptions>()
    .BindConfiguration(AiEngineOptions.Section)
    .Validate(o => !string.IsNullOrWhiteSpace(o.ModelPath), $"{AiEngineOptions.Section}:ModelPath is required.")
    .ValidateOnStart();
builder.Services.AddSingleton<IAiEngine>(AiEngineFactory.Create);

builder.Services.AddSingleton<IGameService, InMemoryGameService>();
builder.Services.AddHostedService<GameCleanupWorker>();

// AI turns run in the background and reach clients through the SignalR hub.
builder.Services.AddSingleton<AiTurnQueue>();
builder.Services.AddSingleton<IAiTurnScheduler>(sp => sp.GetRequiredService<AiTurnQueue>());
builder.Services.AddSingleton<IGameNotifier, SignalRGameNotifier>();
builder.Services.AddHostedService<AiTurnWorker>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}
else
{
    // In Development the Angular dev server proxies to the plain-HTTP endpoint.
    app.UseHttpsRedirection();
}

app.UseAuthorization();
app.MapControllers();
app.MapHub<GameHub>(GameHub.Path);

app.Run();

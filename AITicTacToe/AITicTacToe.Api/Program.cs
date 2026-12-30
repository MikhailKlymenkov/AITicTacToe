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

// Answers once the AI Engine is loaded; the frontend waits for it before offering to start a game.
builder.Services.AddHealthChecks().AddCheck<AiEngineHealthCheck>("ai-engine");

// A frontend hosted on another origin (in production) must be allowed explicitly. Credentials are needed by the
// SignalR client, and require naming the exact origins. In development the Angular dev server proxies instead.
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(options => options.AddDefaultPolicy(policy => policy
    .WithOrigins(allowedOrigins)
    .AllowAnyHeader()
    .AllowAnyMethod()
    .AllowCredentials()));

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

app.UseCors();
app.UseAuthorization();
app.MapControllers();
app.MapHub<GameHub>(GameHub.Path);
app.MapHealthChecks("/api/health");

app.Run();

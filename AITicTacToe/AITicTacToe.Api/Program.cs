using System.Text.Json.Serialization;
using AITicTacToe.Api.Ai;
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

// Phase 1 placeholders. Swap these registrations when the real game logic / AI Engine arrive.
builder.Services.AddSingleton<IAiEngine, PlaceholderAiEngine>();
builder.Services.AddSingleton<IGameService, InMemoryGameService>();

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

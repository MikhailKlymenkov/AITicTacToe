using AITicTacToe.Training;
using Microsoft.Extensions.Configuration;

// Trains the AI Engine's model by self-play, independently of the web app. Settings come from trainingsettings.json
// and can be overridden on the command line, e.g. dotnet run -c Release -- --Episodes 5000.
var configuration = new ConfigurationBuilder()
    .SetBasePath(AppContext.BaseDirectory)
    .AddJsonFile("trainingsettings.json", optional: true)
    .AddCommandLine(args)
    .Build();

var options = configuration.Get<TrainingOptions>() ?? new TrainingOptions();
var errors = options.Validate().ToList();
if (errors.Count > 0)
{
    foreach (var error in errors)
        Console.Error.WriteLine(error);
    return 1;
}

// Ctrl+C finishes the current game, then saves the model and exits; a second Ctrl+C kills the process.
using var stop = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) =>
{
    if (stop.IsCancellationRequested)
        return;

    e.Cancel = true;
    stop.Cancel();
    Console.WriteLine("Stopping after this game; the model will be saved.");
};

new SelfPlayTraining(options, Console.Out).Run(stop.Token);
return 0;

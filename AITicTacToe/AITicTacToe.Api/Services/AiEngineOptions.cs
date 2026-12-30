namespace AITicTacToe.Api.Services;

/// <summary>Settings from the <c>AiEngine</c> configuration section.</summary>
public sealed class AiEngineOptions
{
    public const string Section = "AiEngine";

    /// <summary>
    /// The trained model to play with, as saved by AITicTacToe.Training; a relative path is resolved against the
    /// content root (the API project folder in development). Pointing it at a checkpoint selects that model.
    /// </summary>
    public string ModelPath { get; set; } = "../models/tictactoe-dqn.dat";
}

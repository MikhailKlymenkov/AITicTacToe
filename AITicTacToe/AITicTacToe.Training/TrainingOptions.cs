namespace AITicTacToe.Training;

/// <summary>
/// Training hyperparameters and file locations. Defaults come from <c>trainingsettings.json</c>; any of them can be
/// overridden on the command line, e.g. <c>dotnet run -- --Episodes 5000 --LearningRate 0.0003</c>.
/// Relative paths are resolved against the current directory.
/// </summary>
public sealed class TrainingOptions
{
    /// <summary>Self-play games to play.</summary>
    public int Episodes { get; set; } = 30_000;

    /// <summary>Adam learning rate.</summary>
    public double LearningRate { get; set; } = 0.0005;

    /// <summary>Discount factor γ of the Bellman equation, applied per move; below 1 it prefers quicker wins.</summary>
    public double DiscountFactor { get; set; } = 0.98;

    /// <summary>Transitions per gradient step.</summary>
    public int BatchSize { get; set; } = 64;

    /// <summary>Transitions kept in the replay buffer; the oldest are overwritten.</summary>
    public int ReplayCapacity { get; set; } = 200_000;

    /// <summary>Transitions to collect before training starts.</summary>
    public int MinReplaySize { get; set; } = 5_000;

    /// <summary>One gradient step after this many self-play moves.</summary>
    public int TrainEveryMoves { get; set; } = 2;

    /// <summary>Gradient steps between copies of the online network into the target network.</summary>
    public int TargetUpdateInterval { get; set; } = 1_000;

    /// <summary>Exploration rate of the first episode.</summary>
    public double EpsilonStart { get; set; } = 1.0;

    /// <summary>Exploration rate after <see cref="EpsilonDecayEpisodes"/>; it stays there.</summary>
    public double EpsilonEnd { get; set; } = 0.05;

    /// <summary>Episodes over which epsilon falls linearly from start to end.</summary>
    public int EpsilonDecayEpisodes { get; set; } = 20_000;

    /// <summary>Double DQN: the online network picks the next move and the target network values it.</summary>
    public bool DoubleDqn { get; set; } = true;

    /// <summary>Trains each sampled transition in a random one of the board's 8 rotations and reflections.</summary>
    public bool UseSymmetries { get; set; } = true;

    /// <summary>Largest gradient norm per step; 0 turns clipping off.</summary>
    public double GradientClipNorm { get; set; } = 1.0;

    /// <summary>Reward for a drawn game, from the side of the player who made the last move.</summary>
    public double DrawReward { get; set; } = 0.0;

    /// <summary>Episodes between progress lines.</summary>
    public int LogInterval { get; set; } = 250;

    /// <summary>Episodes between evaluations against the benchmark opponents; 0 turns evaluation off.</summary>
    public int EvaluationInterval { get; set; } = 2_000;

    /// <summary>Games per opponent and evaluation, half of them with the model moving first.</summary>
    public int EvaluationGames { get; set; } = 100;

    /// <summary>Episodes between checkpoints; 0 turns checkpoints off.</summary>
    public int CheckpointInterval { get; set; } = 2_000;

    public string CheckpointDirectory { get; set; } = "../models/checkpoints";

    /// <summary>Where the final model is saved; also when training is stopped with Ctrl+C.</summary>
    public string ModelPath { get; set; } = "../models/tictactoe-dqn.dat";

    /// <summary>A saved model to continue training from; empty to start from random weights.</summary>
    public string? InitialModel { get; set; }

    /// <summary>Seed for reproducible runs; empty for a different run every time.</summary>
    public int? Seed { get; set; }

    /// <summary>
    /// Torch CPU threads; 0 keeps Torch's default. A few threads suit this small network best: with all cores the
    /// threads mostly wait for each other and training gets several times slower.
    /// </summary>
    public int Threads { get; set; } = 4;

    public IEnumerable<string> Validate()
    {
        if (Episodes <= 0) yield return $"{nameof(Episodes)} must be positive.";
        if (LearningRate <= 0) yield return $"{nameof(LearningRate)} must be positive.";
        if (DiscountFactor is <= 0 or > 1) yield return $"{nameof(DiscountFactor)} must be in (0, 1].";
        if (BatchSize <= 0) yield return $"{nameof(BatchSize)} must be positive.";
        if (ReplayCapacity < BatchSize) yield return $"{nameof(ReplayCapacity)} must be at least {nameof(BatchSize)}.";
        if (MinReplaySize < BatchSize || MinReplaySize > ReplayCapacity)
            yield return $"{nameof(MinReplaySize)} must be between {nameof(BatchSize)} and {nameof(ReplayCapacity)}.";
        if (TrainEveryMoves <= 0) yield return $"{nameof(TrainEveryMoves)} must be positive.";
        if (TargetUpdateInterval <= 0) yield return $"{nameof(TargetUpdateInterval)} must be positive.";
        if (EpsilonStart is < 0 or > 1 || EpsilonEnd is < 0 or > 1) yield return "Epsilon values must be in [0, 1].";
        if (EpsilonDecayEpisodes < 0) yield return $"{nameof(EpsilonDecayEpisodes)} must not be negative.";
        if (GradientClipNorm < 0) yield return $"{nameof(GradientClipNorm)} must not be negative.";
        if (DrawReward is < -1 or > 1) yield return $"{nameof(DrawReward)} must be in [-1, 1].";
        if (LogInterval <= 0) yield return $"{nameof(LogInterval)} must be positive.";
        if (EvaluationInterval < 0 || CheckpointInterval < 0) yield return "Intervals must not be negative.";
        if (EvaluationGames <= 0) yield return $"{nameof(EvaluationGames)} must be positive.";
        if (string.IsNullOrWhiteSpace(ModelPath)) yield return $"{nameof(ModelPath)} is required.";
        if (string.IsNullOrWhiteSpace(CheckpointDirectory)) yield return $"{nameof(CheckpointDirectory)} is required.";
        if (Threads < 0) yield return $"{nameof(Threads)} must not be negative.";
    }
}

using System.Diagnostics;
using AITicTacToe.AiEngine;
using TorchSharp;

namespace AITicTacToe.Training;

/// <summary>
/// The training loop: the model plays both sides of each game with an epsilon-greedy policy, every move goes into the
/// replay buffer, and the <see cref="DqnTrainer"/> learns from random batches of it. Evaluates against benchmark
/// opponents and saves checkpoints along the way, and the final model at the end.
/// </summary>
public sealed class SelfPlayTraining(TrainingOptions options, TextWriter log)
{
    private readonly Stopwatch _clock = Stopwatch.StartNew();

    /// <summary>Trains until all episodes are played or <paramref name="cancellationToken"/> fires; saves the model either way.</summary>
    public void Run(CancellationToken cancellationToken)
    {
        var random = options.Seed is { } seed ? new Random(seed) : new Random();
        if (options.Seed is { } torchSeed)
            torch.manual_seed(torchSeed);
        if (options.Threads > 0)
            torch.set_num_threads(options.Threads);

        using var online = LoadInitialModel();
        using var trainer = new DqnTrainer(online, options, random);
        var buffer = new ReplayBuffer(options.ReplayCapacity);
        var stats = new IntervalStats();
        long moves = 0;

        var episode = 0;
        while (episode < options.Episodes && !cancellationToken.IsCancellationRequested)
        {
            episode++;
            var epsilon = Epsilon(episode);
            var board = new TrainingBoard();
            MoveOutcome outcome;
            do
            {
                var state = board.ToRelative();
                var action = random.NextDouble() < epsilon
                    ? RandomEmptyCell(board, random)
                    : online.SelectBestAction(state)!.Value;

                outcome = board.Play(action);
                var reward = outcome switch
                {
                    MoveOutcome.Won => 1f,
                    MoveOutcome.Draw => (float)options.DrawReward,
                    _ => 0f
                };
                buffer.Add(new Transition(state, action, reward, outcome != MoveOutcome.InProgress));

                moves++;
                if (buffer.Count >= options.MinReplaySize && moves % options.TrainEveryMoves == 0)
                    stats.AddLoss(trainer.Step(buffer));
            }
            while (outcome == MoveOutcome.InProgress);

            stats.AddGame(board, outcome);

            if (episode % options.LogInterval == 0)
            {
                Log($"episode {episode:N0}/{options.Episodes:N0}  epsilon={epsilon:0.000}  replay={buffer.Count:N0}  " +
                    $"steps={trainer.Steps:N0}  {stats}");
                stats = new IntervalStats();
            }

            if (options.EvaluationInterval > 0 && episode % options.EvaluationInterval == 0)
                Evaluate(online, random);

            if (options.CheckpointInterval > 0 && episode % options.CheckpointInterval == 0)
            {
                var path = Path.Combine(options.CheckpointDirectory, $"tictactoe-dqn-episode-{episode:D6}.dat");
                online.Save(path);
                Log($"checkpoint saved: {Path.GetFullPath(path)}");
            }
        }

        if (cancellationToken.IsCancellationRequested)
            Log($"stopped after {episode:N0} episodes");

        online.Save(options.ModelPath);
        Log($"model saved: {Path.GetFullPath(options.ModelPath)}");
    }

    private QNetwork LoadInitialModel()
    {
        if (string.IsNullOrWhiteSpace(options.InitialModel))
        {
            Log("starting from random weights");
            return new QNetwork();
        }

        Log($"continuing from {Path.GetFullPath(options.InitialModel)}");
        return QNetwork.Load(options.InitialModel);
    }

    /// <summary>Falls linearly from start to end over the decay episodes, then stays at the end value.</summary>
    private double Epsilon(int episode)
    {
        if (options.EpsilonDecayEpisodes == 0)
            return options.EpsilonEnd;

        var progress = Math.Min(1.0, (episode - 1) / (double)options.EpsilonDecayEpisodes);
        return options.EpsilonStart + (options.EpsilonEnd - options.EpsilonStart) * progress;
    }

    private void Evaluate(QNetwork online, Random random)
    {
        var model = new GreedyModelPlayer(online);
        Log($"  vs random:   {Evaluator.Play(model, new RandomPlayer(random), options.EvaluationGames)}");
        Log($"  vs tactical: {Evaluator.Play(model, new TacticalPlayer(random), options.EvaluationGames)}");
    }

    private static int RandomEmptyCell(TrainingBoard board, Random random)
    {
        var empty = board.EmptyCells();
        return empty[random.Next(empty.Count)];
    }

    private void Log(string message) => log.WriteLine($"[{_clock.Elapsed:hh\\:mm\\:ss}] {message}");

    /// <summary>Self-play statistics since the last progress line.</summary>
    private sealed class IntervalStats
    {
        private readonly Stopwatch _elapsed = Stopwatch.StartNew();
        private int _games, _moves, _firstPlayerWins, _secondPlayerWins, _draws, _lossCount;
        private double _lossSum;

        public void AddLoss(float loss)
        {
            _lossSum += loss;
            _lossCount++;
        }

        public void AddGame(TrainingBoard board, MoveOutcome outcome)
        {
            _games++;
            _moves += board.MoveCount;
            if (outcome == MoveOutcome.Draw)
                _draws++;
            else if (board.MoveCount % 2 == 1)
                _firstPlayerWins++;
            else
                _secondPlayerWins++;
        }

        public override string ToString()
        {
            var loss = _lossCount > 0 ? $"{_lossSum / _lossCount:0.0000}" : "-";
            return $"loss={loss}  moves/game={(double)_moves / _games:0.0}  " +
                   $"X won {Percent(_firstPlayerWins)} / O won {Percent(_secondPlayerWins)} / drawn {Percent(_draws)}  " +
                   $"({_games / _elapsed.Elapsed.TotalSeconds:0.0} games/s)";
        }

        private string Percent(int count) => $"{100.0 * count / _games:0}%";
    }
}

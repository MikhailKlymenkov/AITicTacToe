using AITicTacToe.AiEngine;
using AITicTacToe.Domain;
using TorchSharp;
using static TorchSharp.torch;

namespace AITicTacToe.Training;

/// <summary>
/// The DQN learner: an online network trained on replayed transitions against a periodically synchronised target
/// network.
/// <para>
/// Every state is seen by the player to move and the game is zero-sum, so the state after a move is valued by the
/// opponent, and its value for the mover is the negative (negamax). The Bellman target of a move is therefore
/// <c>y = r</c> when it ends the game and <c>y = -γ · max_a' Q_target(s', a')</c> otherwise, where the maximum runs
/// over the empty cells of s' only.
/// </para>
/// </summary>
public sealed class DqnTrainer : IDisposable
{
    private const int Size = GameRules.BoardSize;

    // Below the lowest Q-value the tanh output can take, so masked (occupied) cells never win a maximum.
    private const float OccupiedValue = -2f;

    private readonly TrainingOptions _options;
    private readonly Random _random;
    private readonly QNetwork _target = new();
    private readonly optim.Optimizer _optimizer;

    /// <param name="online">The network being trained; the caller keeps ownership.</param>
    public DqnTrainer(QNetwork online, TrainingOptions options, Random random)
    {
        Online = online;
        _options = options;
        _random = random;
        _optimizer = optim.Adam(online.parameters(), options.LearningRate);

        Online.train();
        _target.eval();
        SyncTarget();
    }

    public QNetwork Online { get; }

    /// <summary>Gradient steps taken so far.</summary>
    public long Steps { get; private set; }

    /// <summary>Samples a batch, takes one gradient step on the Huber loss and returns that loss.</summary>
    public float Step(ReplayBuffer buffer)
    {
        var batchSize = _options.BatchSize;
        var batch = buffer.Sample(batchSize, _random);

        var states = new float[batchSize * BoardEncoder.InputLength];
        var nextStates = new float[batchSize * BoardEncoder.InputLength];
        var nextOccupied = new bool[batchSize * BoardEncoder.CellCount];
        var actions = new long[batchSize];
        var rewards = new float[batchSize];
        var continues = new float[batchSize];

        for (var i = 0; i < batchSize; i++)
        {
            var transition = batch[i];
            var state = transition.State;
            var action = transition.Action;
            if (_options.UseSymmetries)
            {
                var symmetry = _random.Next(BoardSymmetry.Count);
                state = BoardSymmetry.MapBoard(symmetry, state);
                action = BoardSymmetry.MapAction(symmetry, action);
            }

            var next = NextState(state, action);
            BoardEncoder.Encode(state, states.AsSpan(i * BoardEncoder.InputLength, BoardEncoder.InputLength));
            BoardEncoder.Encode(next, nextStates.AsSpan(i * BoardEncoder.InputLength, BoardEncoder.InputLength));
            for (var cell = 0; cell < BoardEncoder.CellCount; cell++)
                nextOccupied[i * BoardEncoder.CellCount + cell] = next[cell] != 0;

            actions[i] = action;
            rewards[i] = transition.Reward;
            continues[i] = transition.Done ? 0f : 1f;
        }

        using var scope = NewDisposeScope();
        long[] boardShape = [batchSize, BoardEncoder.Planes, Size, Size];
        var stateTensor = tensor(states, boardShape);
        var nextStateTensor = tensor(nextStates, boardShape);

        Tensor targets;
        using (no_grad())
        {
            var occupied = tensor(nextOccupied, [batchSize, BoardEncoder.CellCount]);
            var nextTargetQ = _target.forward(nextStateTensor);

            Tensor nextValue;
            if (_options.DoubleDqn)
            {
                var nextAction = Online.forward(nextStateTensor).masked_fill(occupied, OccupiedValue).argmax(1, keepdim: true);
                nextValue = nextTargetQ.gather(1, nextAction).squeeze(1);
            }
            else
            {
                nextValue = nextTargetQ.masked_fill(occupied, OccupiedValue).max(1).values;
            }

            // Bellman equation from the mover's side: the next state's value belongs to the opponent, hence the minus.
            targets = tensor(rewards) - _options.DiscountFactor * tensor(continues) * nextValue;
        }

        var predicted = Online.forward(stateTensor).gather(1, tensor(actions).unsqueeze(1)).squeeze(1);
        var loss = nn.functional.smooth_l1_loss(predicted, targets);

        _optimizer.zero_grad();
        loss.backward();
        if (_options.GradientClipNorm > 0)
            nn.utils.clip_grad_norm_(Online.parameters(), _options.GradientClipNorm);
        _optimizer.step();

        Steps++;
        if (Steps % _options.TargetUpdateInterval == 0)
            SyncTarget();

        return loss.item<float>();
    }

    public void Dispose()
    {
        _optimizer.Dispose();
        _target.Dispose();
    }

    /// <summary>The board after the mover plays <paramref name="action"/>, seen by the opponent who moves next.</summary>
    private static sbyte[] NextState(ReadOnlySpan<sbyte> state, int action)
    {
        var next = new sbyte[BoardEncoder.CellCount];
        for (var cell = 0; cell < next.Length; cell++)
            next[cell] = (sbyte)-state[cell];

        next[action] = -1;
        return next;
    }

    private void SyncTarget()
    {
        using var noGrad = no_grad();
        _target.load_state_dict(Online.state_dict());
    }
}

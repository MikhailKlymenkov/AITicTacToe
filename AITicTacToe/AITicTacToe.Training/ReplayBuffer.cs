namespace AITicTacToe.Training;

/// <summary>
/// One self-play move: the relative board before it (seen by the mover), the cell played, and what came of it.
/// The next state is not stored, because it follows from the two: the board with the move played, seen by the
/// opponent (see <see cref="DqnTrainer"/>).
/// </summary>
/// <param name="Reward">+1 for a win, the draw reward for a draw, 0 while the game goes on.</param>
/// <param name="Done">Whether the move ended the game.</param>
public sealed record Transition(sbyte[] State, int Action, float Reward, bool Done);

/// <summary>Experience replay: a fixed-size ring buffer of transitions, sampled uniformly.</summary>
public sealed class ReplayBuffer(int capacity)
{
    private readonly Transition[] _items = new Transition[capacity];
    private int _next;

    public int Count { get; private set; }

    public void Add(Transition transition)
    {
        _items[_next] = transition;
        _next = (_next + 1) % _items.Length;
        Count = Math.Min(Count + 1, _items.Length);
    }

    /// <summary>Picks <paramref name="count"/> transitions at random, with replacement.</summary>
    public Transition[] Sample(int count, Random random)
    {
        var sample = new Transition[count];
        for (var i = 0; i < count; i++)
            sample[i] = _items[random.Next(Count)];

        return sample;
    }
}

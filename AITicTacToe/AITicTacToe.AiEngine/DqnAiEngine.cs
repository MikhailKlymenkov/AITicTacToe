using AITicTacToe.Domain;

namespace AITicTacToe.AiEngine;

/// <summary>
/// The AI Engine: plays the empty cell with the highest Q-value according to a trained <see cref="QNetwork"/> (see the
/// AITicTacToe.Training project). Greedy and therefore deterministic: the same board always gets the same move.
/// </summary>
public sealed class DqnAiEngine : IAiEngine, IDisposable
{
    private readonly QNetwork _network;

    // Torch modules are not documented as safe for concurrent use; moves are picked one at a time.
    private readonly Lock _gate = new();

    /// <param name="network">The model to play with; the engine takes ownership and disposes it.</param>
    public DqnAiEngine(QNetwork network)
    {
        _network = network;
        network.eval();
    }

    public Task<BoardPosition?> SelectMoveAsync(GameSnapshot game, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var board = BoardEncoder.ToRelative(game);
        int? action;
        lock (_gate)
            action = _network.SelectBestAction(board);

        return Task.FromResult(action is { } a ? BoardEncoder.ToPosition(a) : (BoardPosition?)null);
    }

    public void Dispose() => _network.Dispose();
}

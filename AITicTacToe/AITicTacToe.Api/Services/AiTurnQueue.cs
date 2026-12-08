using System.Threading.Channels;

namespace AITicTacToe.Api.Services;

/// <summary>In-memory queue of games waiting for an AI move; drained by <see cref="AiTurnWorker"/>.</summary>
public sealed class AiTurnQueue : IAiTurnScheduler
{
    private readonly Channel<Guid> _channel =
        Channel.CreateUnbounded<Guid>(new UnboundedChannelOptions { SingleReader = true });

    public ChannelReader<Guid> Reader => _channel.Reader;

    public void Schedule(Guid gameId) => _channel.Writer.TryWrite(gameId);
}

using System.Threading.Channels;
using Workora.Application.Common.Interfaces;
using Workora.Shared.Constants.Domain;

namespace Workora.Infrastructure.Push;

/// <summary>
/// Push messages waiting in memory for the background sender. Push is best effort: messages still waiting when the server stops are
/// lost (the notification itself is kept in the bell), and the oldest are dropped when too many wait.
/// </summary>
public sealed class PushQueue : IPushQueue
{
    private readonly Channel<PushJob> _channel = Channel.CreateBounded<PushJob>(new BoundedChannelOptions(PushLimits.QueueCapacity)
    {
        FullMode = BoundedChannelFullMode.DropOldest,
        SingleReader = true,
    });

    public void Enqueue(PushJob job)
    {
        if (job.Targets.Count > 0) _channel.Writer.TryWrite(job);
    }

    public ValueTask<PushJob> DequeueAsync(CancellationToken cancellationToken) => _channel.Reader.ReadAsync(cancellationToken);
}

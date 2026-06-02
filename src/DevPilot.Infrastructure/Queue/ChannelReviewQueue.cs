using System.Runtime.CompilerServices;
using System.Threading.Channels;
using DevPilot.Application.Commands;
using DevPilot.Application.Interfaces;

namespace DevPilot.Infrastructure.Queue;

public sealed class ChannelReviewQueue : IReviewQueue
{
    private readonly Channel<ReviewPullRequestCommand> _channel =
        Channel.CreateBounded<ReviewPullRequestCommand>(new BoundedChannelOptions(500)
        {
            FullMode = BoundedChannelFullMode.Wait,
            SingleWriter = false,
            SingleReader = false
        });

    public ValueTask EnqueueAsync(ReviewPullRequestCommand command, CancellationToken ct = default)
        => _channel.Writer.WriteAsync(command, ct);

    public async IAsyncEnumerable<ReviewPullRequestCommand> ReadAllAsync(
        [EnumeratorCancellation] CancellationToken ct = default)
    {
        await foreach (var cmd in _channel.Reader.ReadAllAsync(ct))
            yield return cmd;
    }
}

using DevPilot.Application.Commands;

namespace DevPilot.Application.Interfaces;

public interface IReviewQueue
{
    ValueTask EnqueueAsync(ReviewPullRequestCommand command, CancellationToken ct = default);
    IAsyncEnumerable<ReviewPullRequestCommand> ReadAllAsync(CancellationToken ct = default);
}

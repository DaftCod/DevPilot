using DevPilot.Application.Notifications;
using MediatR;
using Microsoft.AspNetCore.SignalR;

namespace DevPilot.Api.Hubs;

public sealed class ReviewCompletedNotificationHandler(IHubContext<ReviewHub> hub)
    : INotificationHandler<ReviewCompletedNotification>
{
    public async Task Handle(ReviewCompletedNotification notification, CancellationToken cancellationToken)
    {
        await hub.Clients.Group($"review-{notification.ReviewId}")
            .SendAsync("ReviewCompleted", new
            {
                reviewId = notification.ReviewId,
                repoFullName = notification.RepoFullName,
                prNumber = notification.PrNumber
            }, cancellationToken);

        await hub.Clients.All.SendAsync("ReviewListUpdated", new { reviewId = notification.ReviewId }, cancellationToken);
    }
}

using Microsoft.AspNetCore.SignalR;

namespace DevPilot.Api.Hubs;

public class ReviewHub : Hub
{
    public async Task JoinReviewGroup(string reviewId)
        => await Groups.AddToGroupAsync(Context.ConnectionId, $"review-{reviewId}");

    public async Task LeaveReviewGroup(string reviewId)
        => await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"review-{reviewId}");
}

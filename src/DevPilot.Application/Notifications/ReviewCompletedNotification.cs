using MediatR;

namespace DevPilot.Application.Notifications;

public record ReviewCompletedNotification(Guid ReviewId, string RepoFullName, int PrNumber) : INotification;

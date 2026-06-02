using DevPilot.Application.Behaviors;
using MediatR;

namespace DevPilot.Application.Commands;

public record ReviewPullRequestCommand(
    string RepoFullName,
    int PrNumber,
    string CommitSha,
    string? DiffContent = null,
    string? IdempotencyKey = null) : IRequest<Guid>, IIdempotentRequest;

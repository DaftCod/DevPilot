using DevPilot.Application.DTOs;
using Refit;

namespace DevPilot.Application.Interfaces;

public interface IGitHubApi
{
    [Get("/repos/{owner}/{repo}/pulls/{number}/files")]
    Task<IReadOnlyList<PrFile>> GetPullFilesAsync(
        string owner,
        string repo,
        int number,
        [Query] int page = 1,
        [Query] int per_page = 100,
        CancellationToken cancellationToken = default);

    [Post("/repos/{owner}/{repo}/pulls/{number}/reviews")]
    Task PostReviewAsync(
        string owner,
        string repo,
        int number,
        [Body] CreateReviewRequest body,
        CancellationToken cancellationToken = default);
}

public record CreateReviewRequest(
    string Body,
    string Event = "COMMENT");

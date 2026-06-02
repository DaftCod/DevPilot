using DevPilot.Application.DTOs;

namespace DevPilot.Application.Interfaces;

public interface IAnthropicReviewService
{
    Task<ReviewResult> ReviewAsync(string diffChunk, RepoContext context, CancellationToken ct = default);
}

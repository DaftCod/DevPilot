using DevPilot.Domain.Entities;

namespace DevPilot.Application.Interfaces;

public interface IReviewRepository
{
    Task<Review?> FindAsync(string repoFullName, int prNumber, string commitSha, CancellationToken ct = default);
    Task<Review?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<Review>> ListAsync(int skip = 0, int take = 50, CancellationToken ct = default);
    Task AddAsync(Review review, CancellationToken ct = default);
    Task SaveChangesAsync(CancellationToken ct = default);
}

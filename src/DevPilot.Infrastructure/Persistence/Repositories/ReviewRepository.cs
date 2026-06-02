using DevPilot.Application.Interfaces;
using DevPilot.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace DevPilot.Infrastructure.Persistence.Repositories;

public sealed class ReviewRepository(AppDbContext db) : IReviewRepository
{
    public Task<Review?> FindAsync(string repoFullName, int prNumber, string commitSha, CancellationToken ct)
        => db.Reviews
            .Include(r => r.Findings)
            .FirstOrDefaultAsync(r =>
                r.RepoFullName == repoFullName &&
                r.PrNumber == prNumber &&
                r.CommitSha == commitSha, ct);

    public Task<Review?> GetByIdAsync(Guid id, CancellationToken ct)
        => db.Reviews
            .Include(r => r.Findings)
            .FirstOrDefaultAsync(r => r.Id == id, ct);

    public async Task<IReadOnlyList<Review>> ListAsync(int skip, int take, CancellationToken ct)
        => await db.Reviews
            .OrderByDescending(r => r.CreatedAt)
            .Skip(skip)
            .Take(take)
            .ToListAsync(ct);

    public async Task AddAsync(Review review, CancellationToken ct)
        => await db.Reviews.AddAsync(review, ct);

    public Task SaveChangesAsync(CancellationToken ct)
        => db.SaveChangesAsync(ct);
}

using DevPilot.Application.Interfaces;
using DevPilot.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace DevPilot.Infrastructure.Persistence.Repositories;

public sealed class RepositoryConfigRepository(AppDbContext db) : IRepositoryConfigRepository
{
    public Task<RepositoryConfig?> FindAsync(string repoFullName, CancellationToken ct)
        => db.RepositoryConfigs.FirstOrDefaultAsync(c => c.RepoFullName == repoFullName, ct);

    public async Task AddAsync(RepositoryConfig config, CancellationToken ct)
        => await db.RepositoryConfigs.AddAsync(config, ct);

    public Task SaveChangesAsync(CancellationToken ct)
        => db.SaveChangesAsync(ct);
}

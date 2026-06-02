using DevPilot.Domain.Entities;

namespace DevPilot.Application.Interfaces;

public interface IRepositoryConfigRepository
{
    Task<RepositoryConfig?> FindAsync(string repoFullName, CancellationToken ct = default);
    Task AddAsync(RepositoryConfig config, CancellationToken ct = default);
    Task SaveChangesAsync(CancellationToken ct = default);
}

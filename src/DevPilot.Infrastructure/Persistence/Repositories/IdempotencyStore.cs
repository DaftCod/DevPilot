using System.Text.Json;
using DevPilot.Application.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace DevPilot.Infrastructure.Persistence.Repositories;

public sealed class IdempotencyStore(AppDbContext db) : IIdempotencyStore
{
    public async Task<T?> GetAsync<T>(string key, CancellationToken ct) where T : class
    {
        var record = await db.IdempotencyRecords.AsNoTracking()
            .FirstOrDefaultAsync(r => r.Key == key, ct);
        if (record is null) return null;
        return JsonSerializer.Deserialize<T>(record.ResponseJson);
    }

    public async Task SetAsync<T>(string key, T value, CancellationToken ct) where T : class
    {
        var json = JsonSerializer.Serialize(value);
        var record = new IdempotencyRecord { Key = key, ResponseJson = json };
        db.IdempotencyRecords.Add(record);
        await db.SaveChangesAsync(ct);
    }
}

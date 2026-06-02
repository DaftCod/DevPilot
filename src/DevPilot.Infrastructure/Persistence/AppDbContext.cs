using DevPilot.Domain.Entities;
using DevPilot.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace DevPilot.Infrastructure.Persistence;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Review> Reviews => Set<Review>();
    public DbSet<Finding> Findings => Set<Finding>();
    public DbSet<RepositoryConfig> RepositoryConfigs => Set<RepositoryConfig>();
    public DbSet<IdempotencyRecord> IdempotencyRecords => Set<IdempotencyRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Review>(e =>
        {
            e.HasKey(r => r.Id);
            e.Property(r => r.RepoFullName).HasMaxLength(200).IsRequired();
            e.Property(r => r.CommitSha).HasMaxLength(40);
            e.Property(r => r.Summary).HasMaxLength(4000);
            e.Property(r => r.Status).HasConversion<string>();

            e.HasIndex(r => new { r.RepoFullName, r.PrNumber, r.CommitSha }).IsUnique();

            e.HasMany(r => r.Findings)
             .WithOne(f => f.Review!)
             .HasForeignKey(f => f.ReviewId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Finding>(e =>
        {
            e.HasKey(f => f.Id);
            e.Property(f => f.FilePath).HasMaxLength(500).IsRequired();
            e.Property(f => f.Message).HasMaxLength(2000).IsRequired();
            e.Property(f => f.Suggestion).HasMaxLength(2000);
            e.Property(f => f.Category).HasConversion<string>();
            e.Property(f => f.Severity).HasConversion<string>();

            e.HasIndex(f => new { f.ReviewId, f.Severity });
        });

        modelBuilder.Entity<RepositoryConfig>(e =>
        {
            e.HasKey(c => c.Id);
            e.Property(c => c.RepoFullName).HasMaxLength(200).IsRequired();
            e.HasIndex(c => c.RepoFullName).IsUnique();
        });

        modelBuilder.Entity<IdempotencyRecord>(e =>
        {
            e.HasKey(r => r.Key);
            e.Property(r => r.Key).HasMaxLength(500);
            e.Property(r => r.ResponseJson).HasColumnType("text");
        });
    }
}

public class IdempotencyRecord
{
    public string Key { get; set; } = string.Empty;
    public string ResponseJson { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

using DevPilot.Domain.Enums;

namespace DevPilot.Domain.Entities;

public class Review
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public string RepoFullName { get; private set; } = string.Empty;
    public int PrNumber { get; private set; }
    public string CommitSha { get; private set; } = string.Empty;
    public ReviewStatus Status { get; private set; } = ReviewStatus.Queued;
    public string Summary { get; private set; } = string.Empty;
    public int OverallScore { get; private set; }
    public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;
    public DateTime? CompletedAt { get; private set; }

    private readonly List<Finding> _findings = [];
    public IReadOnlyList<Finding> Findings => _findings.AsReadOnly();

    private Review() { }

    public static Review Create(string repoFullName, int prNumber, string commitSha)
        => new()
        {
            RepoFullName = repoFullName,
            PrNumber = prNumber,
            CommitSha = commitSha,
            Status = ReviewStatus.Queued
        };

    public void MarkRunning() => Status = ReviewStatus.Running;

    public void Complete(string summary, int overallScore, IEnumerable<Finding> findings)
    {
        Summary = summary;
        OverallScore = Math.Clamp(overallScore, 0, 100);
        Status = ReviewStatus.Completed;
        CompletedAt = DateTime.UtcNow;
        _findings.AddRange(findings);
    }

    public void Fail()
    {
        Status = ReviewStatus.Failed;
        CompletedAt = DateTime.UtcNow;
    }
}

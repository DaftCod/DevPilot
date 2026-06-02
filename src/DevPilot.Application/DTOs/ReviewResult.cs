using DevPilot.Domain.Enums;

namespace DevPilot.Application.DTOs;

public record ReviewResult(
    string Summary,
    int OverallScore,
    IReadOnlyList<FindingDto> Findings);

public record FindingDto(
    string File,
    int? Line,
    FindingCategory Category,
    FindingSeverity Severity,
    string Message,
    string? Suggestion);

public record PrFile(
    string Filename,
    string? Patch,
    string Status,
    int Additions,
    int Deletions,
    int Changes);

public record RepoContext(
    string RepoFullName,
    int PrNumber,
    string CommitSha,
    string? McpContext = null);

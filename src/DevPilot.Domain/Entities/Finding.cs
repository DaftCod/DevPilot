using DevPilot.Domain.Enums;

namespace DevPilot.Domain.Entities;

public class Finding
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid ReviewId { get; private set; }
    public string FilePath { get; private set; } = string.Empty;
    public int? LineNumber { get; private set; }
    public FindingCategory Category { get; private set; }
    public FindingSeverity Severity { get; private set; }
    public string Message { get; private set; } = string.Empty;
    public string? Suggestion { get; private set; }

    public Review? Review { get; private set; }

    private Finding() { }

    public static Finding Create(
        Guid reviewId,
        string filePath,
        int? lineNumber,
        FindingCategory category,
        FindingSeverity severity,
        string message,
        string? suggestion = null)
        => new()
        {
            ReviewId = reviewId,
            FilePath = filePath,
            LineNumber = lineNumber,
            Category = category,
            Severity = severity,
            Message = message,
            Suggestion = suggestion
        };
}

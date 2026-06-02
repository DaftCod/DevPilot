using DevPilot.Application.DTOs;

namespace DevPilot.Application.Commands;

public static class DiffParser
{
    public static List<PrFile> Parse(string unifiedDiff)
    {
        var files = new List<PrFile>();
        if (string.IsNullOrWhiteSpace(unifiedDiff)) return files;

        var lines = unifiedDiff.Split('\n');
        string? currentFile = null;
        var patchLines = new List<string>();
        int additions = 0, deletions = 0;

        void FlushFile()
        {
            if (currentFile is null) return;
            var patch = patchLines.Count > 0 ? string.Join("\n", patchLines) : null;
            files.Add(new PrFile(currentFile, patch, "modified", additions, deletions, additions + deletions));
            patchLines.Clear();
            additions = 0;
            deletions = 0;
        }

        foreach (var line in lines)
        {
            if (line.StartsWith("diff --git ", StringComparison.Ordinal))
            {
                FlushFile();
                currentFile = null;
            }
            else if (line.StartsWith("+++ b/", StringComparison.Ordinal))
            {
                currentFile = line[6..].Trim();
            }
            else if (line.StartsWith("Binary files", StringComparison.Ordinal))
            {
                currentFile = null;
            }
            else if (currentFile is not null)
            {
                patchLines.Add(line);
                if (line.StartsWith("+") && !line.StartsWith("+++")) additions++;
                if (line.StartsWith("-") && !line.StartsWith("---")) deletions++;
            }
        }

        FlushFile();
        return files;
    }
}

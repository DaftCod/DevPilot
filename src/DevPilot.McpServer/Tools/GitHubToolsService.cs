using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace DevPilot.McpServer.Tools;

public sealed class GitHubToolsService(IHttpClientFactory httpClientFactory)
{
    private static readonly string[] TraversalPatterns = ["..", "//", "\\"];

    public static void ValidatePath(string path)
    {
        if (TraversalPatterns.Any(p => path.Contains(p)))
            throw new ArgumentException($"Path contains invalid traversal sequence: {path}");
    }

    public HttpClient CreateClient(string? installationToken)
    {
        var client = httpClientFactory.CreateClient("github");
        if (!string.IsNullOrWhiteSpace(installationToken))
            client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", installationToken);
        return client;
    }

    public static async Task<string> ReadFileAsync(
        HttpClient client, string owner, string repo, string path, string gitRef, CancellationToken ct)
    {
        ValidatePath(path);
        var url = $"/repos/{owner}/{repo}/contents/{Uri.EscapeDataString(path)}?ref={Uri.EscapeDataString(gitRef)}";
        var response = await client.GetAsync(url, ct);
        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadAsStringAsync(ct);
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;

        if (root.TryGetProperty("content", out var contentEl) &&
            root.TryGetProperty("encoding", out var encEl) && encEl.GetString() == "base64")
        {
            var b64 = contentEl.GetString()!.Replace("\n", "");
            var decoded = Encoding.UTF8.GetString(Convert.FromBase64String(b64));
            const int maxChars = 8000;
            return decoded.Length > maxChars
                ? decoded[..maxChars] + $"\n\n[Truncated at {maxChars} characters]"
                : decoded;
        }

        return json;
    }

    public static async Task<string> ListFilesAsync(
        HttpClient client, string owner, string repo, string directory, string gitRef, CancellationToken ct)
    {
        ValidatePath(directory);
        var url = $"/repos/{owner}/{repo}/contents/{Uri.EscapeDataString(directory)}?ref={Uri.EscapeDataString(gitRef)}";
        var response = await client.GetAsync(url, ct);
        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadAsStringAsync(ct);
        using var doc = JsonDocument.Parse(json);

        var files = doc.RootElement.EnumerateArray()
            .Select(e => new { name = e.GetProperty("name").GetString(), type = e.GetProperty("type").GetString(), path = e.GetProperty("path").GetString() })
            .ToList();

        return JsonSerializer.Serialize(files);
    }

    public static async Task<string> ListOpenIssuesAsync(
        HttpClient client, string owner, string repo, string labels, CancellationToken ct)
    {
        var url = $"/repos/{owner}/{repo}/issues?state=open{(string.IsNullOrEmpty(labels) ? "" : $"&labels={Uri.EscapeDataString(labels)}")}";
        var response = await client.GetAsync(url, ct);
        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadAsStringAsync(ct);
        using var doc = JsonDocument.Parse(json);

        var issues = doc.RootElement.EnumerateArray()
            .Select(e => new
            {
                number = e.GetProperty("number").GetInt32(),
                title = e.GetProperty("title").GetString(),
                labels = e.GetProperty("labels").EnumerateArray().Select(l => l.GetProperty("name").GetString()).ToList()
            })
            .ToList();

        return JsonSerializer.Serialize(issues);
    }

    public static async Task<string> GetFileHistoryAsync(
        HttpClient client, string owner, string repo, string path, int maxCommits, CancellationToken ct)
    {
        ValidatePath(path);
        var url = $"/repos/{owner}/{repo}/commits?path={Uri.EscapeDataString(path)}&per_page={maxCommits}";
        var response = await client.GetAsync(url, ct);
        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadAsStringAsync(ct);
        using var doc = JsonDocument.Parse(json);

        var commits = doc.RootElement.EnumerateArray()
            .Select(e => new
            {
                sha = e.GetProperty("sha").GetString(),
                message = e.GetProperty("commit").GetProperty("message").GetString()
            })
            .ToList();

        return JsonSerializer.Serialize(commits);
    }

    public static async Task<string> GetCodingConventionsAsync(
        HttpClient client, string owner, string repo, CancellationToken ct)
    {
        var candidates = new[]
        {
            ".editorconfig",
            ".eslintrc.json",
            ".eslintrc.js",
            ".eslintrc.yaml",
            "docs/CONVENTIONS.md"
        };

        foreach (var candidate in candidates)
        {
            try
            {
                return await ReadFileAsync(client, owner, repo, candidate, "HEAD", ct);
            }
            catch (HttpRequestException) { }
        }

        return "No coding conventions file found in the repository root.";
    }
}

using System.ComponentModel;
using ModelContextProtocol.Server;

namespace DevPilot.McpServer.Tools;

[McpServerToolType]
public sealed class GitHubTools(GitHubToolsService service, IHttpContextAccessor httpContextAccessor)
{
    private string? InstallationToken =>
        httpContextAccessor.HttpContext?.Request.Headers["X-Installation-Token"].ToString();

    private (string owner, string repo) ParseRepo()
    {
        var repoFullName = httpContextAccessor.HttpContext?.Request.Headers["X-Repo-FullName"].ToString()
            ?? throw new InvalidOperationException("X-Repo-FullName header is required.");
        var parts = repoFullName.Split('/');
        if (parts.Length != 2) throw new ArgumentException("Invalid repo format. Expected 'owner/repo'.");
        return (parts[0], parts[1]);
    }

    [McpServerTool, Description("Read the content of a file at a specific git ref from the repository.")]
    public async Task<string> read_file(
        [Description("File path within the repository")] string path,
        [Description("Git ref (branch, tag, or commit SHA). Defaults to HEAD.")] string git_ref = "HEAD",
        CancellationToken cancellationToken = default)
    {
        var (owner, repo) = ParseRepo();
        var client = service.CreateClient(InstallationToken);
        return await GitHubToolsService.ReadFileAsync(client, owner, repo, path, git_ref, cancellationToken);
    }

    [McpServerTool, Description("List files in a directory at a specific git ref.")]
    public async Task<string> list_files(
        [Description("Directory path within the repository")] string directory,
        [Description("Git ref (branch, tag, or commit SHA). Defaults to HEAD.")] string git_ref = "HEAD",
        CancellationToken cancellationToken = default)
    {
        var (owner, repo) = ParseRepo();
        var client = service.CreateClient(InstallationToken);
        return await GitHubToolsService.ListFilesAsync(client, owner, repo, directory, git_ref, cancellationToken);
    }

    [McpServerTool, Description("List open issues in the repository, optionally filtered by labels.")]
    public async Task<string> list_open_issues(
        [Description("Comma-separated list of label names to filter by. Leave empty for all open issues.")] string labels = "",
        CancellationToken cancellationToken = default)
    {
        var (owner, repo) = ParseRepo();
        var client = service.CreateClient(InstallationToken);
        return await GitHubToolsService.ListOpenIssuesAsync(client, owner, repo, labels, cancellationToken);
    }

    [McpServerTool, Description("Get the commit history for a specific file.")]
    public async Task<string> file_history(
        [Description("File path within the repository")] string path,
        [Description("Maximum number of commits to return")] int max_commits = 10,
        CancellationToken cancellationToken = default)
    {
        var (owner, repo) = ParseRepo();
        var client = service.CreateClient(InstallationToken);
        return await GitHubToolsService.GetFileHistoryAsync(client, owner, repo, path, max_commits, cancellationToken);
    }

    [McpServerTool, Description("Get the coding conventions from .editorconfig, .eslintrc.*, or docs/CONVENTIONS.md.")]
    public async Task<string> get_coding_conventions(CancellationToken cancellationToken = default)
    {
        var (owner, repo) = ParseRepo();
        var client = service.CreateClient(InstallationToken);
        return await GitHubToolsService.GetCodingConventionsAsync(client, owner, repo, cancellationToken);
    }
}

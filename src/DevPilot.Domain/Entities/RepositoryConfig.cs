namespace DevPilot.Domain.Entities;

public class RepositoryConfig
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public string RepoFullName { get; private set; } = string.Empty;
    public long InstallationId { get; private set; }
    public bool AutoComment { get; private set; }
    public bool Enabled { get; private set; } = true;

    private RepositoryConfig() { }

    public static RepositoryConfig Create(string repoFullName, long installationId, bool autoComment = false)
        => new()
        {
            RepoFullName = repoFullName,
            InstallationId = installationId,
            AutoComment = autoComment
        };

    public void UpdateSettings(bool autoComment, bool enabled)
    {
        AutoComment = autoComment;
        Enabled = enabled;
    }
}

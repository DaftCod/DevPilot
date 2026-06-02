using DevPilot.Application.DTOs;
using DevPilot.Application.Interfaces;
using DevPilot.Application.Notifications;
using DevPilot.Domain.Entities;
using DevPilot.Domain.Enums;
using MediatR;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace DevPilot.Application.Commands;

public sealed class ReviewPullRequestCommandHandler(
    IReviewRepository reviewRepo,
    IRepositoryConfigRepository configRepo,
    IAnthropicReviewService anthropic,
    IGitHubApi gitHub,
    IMediator mediator,
    IConfiguration configuration,
    ILogger<ReviewPullRequestCommandHandler> logger)
    : IRequestHandler<ReviewPullRequestCommand, Guid>
{
    private const int PageSize = 100;

    public async Task<Guid> Handle(ReviewPullRequestCommand request, CancellationToken cancellationToken)
    {
        var existing = await reviewRepo.FindAsync(request.RepoFullName, request.PrNumber, request.CommitSha, cancellationToken);
        if (existing is not null)
        {
            logger.LogInformation("Returning existing review {ReviewId} for {Repo}#{Pr}", existing.Id, request.RepoFullName, request.PrNumber);
            return existing.Id;
        }

        var review = Review.Create(request.RepoFullName, request.PrNumber, request.CommitSha);
        await reviewRepo.AddAsync(review, cancellationToken);
        await reviewRepo.SaveChangesAsync(cancellationToken);

        review.MarkRunning();
        await reviewRepo.SaveChangesAsync(cancellationToken);

        try
        {
            var files = request.DiffContent is not null
                ? ParseDiffToFiles(request.DiffContent)
                : await FetchAllFilesAsync(request.RepoFullName, request.PrNumber, cancellationToken);

            files = files
                .Where(f => f.Patch is not null)
                .Where(f => !IsBinaryFile(f))
                .Where(f => !IsGeneratedFile(f.Filename))
                .ToList();

            var context = new RepoContext(request.RepoFullName, request.PrNumber, request.CommitSha);
            var maxLines = configuration.GetValue("ReviewWorker:MaxDiffLines", 4000);

            ReviewResult result;
            var totalLines = files.Sum(f => f.Patch?.Split('\n').Length ?? 0);

            if (totalLines > maxLines)
            {
                logger.LogInformation("Diff exceeds {MaxLines} lines ({Total}), chunking by file", maxLines, totalLines);
                result = await ReviewInChunksAsync(files, context, cancellationToken);
            }
            else
            {
                var diffChunk = BuildDiffChunk(files);
                result = await anthropic.ReviewAsync(diffChunk, context, cancellationToken);
            }

            var findings = result.Findings.Select(f => Finding.Create(
                review.Id,
                f.File,
                f.Line,
                f.Category,
                f.Severity,
                f.Message,
                f.Suggestion)).ToList();

            review.Complete(result.Summary, result.OverallScore, findings);
            await reviewRepo.SaveChangesAsync(cancellationToken);

            var repoConfig = await configRepo.FindAsync(request.RepoFullName, cancellationToken);
            if (repoConfig?.AutoComment == true)
            {
                await PostGitHubCommentAsync(request, result.Summary, cancellationToken);
            }

            await mediator.Publish(
                new ReviewCompletedNotification(review.Id, request.RepoFullName, request.PrNumber),
                cancellationToken);

            return review.Id;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Review failed for {Repo}#{Pr}", request.RepoFullName, request.PrNumber);
            review.Fail();
            await reviewRepo.SaveChangesAsync(cancellationToken);
            throw;
        }
    }

    private async Task<List<PrFile>> FetchAllFilesAsync(string repoFullName, int prNumber, CancellationToken ct)
    {
        var parts = repoFullName.Split('/');
        var owner = parts[0];
        var repo = parts[1];
        var all = new List<PrFile>();
        var page = 1;

        while (true)
        {
            var batch = await gitHub.GetPullFilesAsync(owner, repo, prNumber, page, PageSize, ct);
            all.AddRange(batch);
            if (batch.Count < PageSize) break;
            page++;
        }

        return all;
    }

    private async Task<ReviewResult> ReviewInChunksAsync(List<PrFile> files, RepoContext context, CancellationToken ct)
    {
        var chunks = files.Select(f => BuildDiffChunk([f])).ToList();
        var tasks = chunks.Select(chunk => anthropic.ReviewAsync(chunk, context, ct));
        var results = await Task.WhenAll(tasks);

        return MergeResults(results);
    }

    private static ReviewResult MergeResults(ReviewResult[] results)
    {
        var allFindings = results.SelectMany(r => r.Findings).ToList();
        var avgScore = results.Length > 0 ? (int)results.Average(r => r.OverallScore) : 0;
        var summary = string.Join("\n\n", results.Where(r => !string.IsNullOrWhiteSpace(r.Summary)).Select(r => r.Summary));
        return new ReviewResult(summary, avgScore, allFindings);
    }

    private async Task PostGitHubCommentAsync(ReviewPullRequestCommand request, string summary, CancellationToken ct)
    {
        try
        {
            var parts = request.RepoFullName.Split('/');
            var body = $"## DevPilot Code Review\n\n{summary}";
            await gitHub.PostReviewAsync(parts[0], parts[1], request.PrNumber, new CreateReviewRequest(body), ct);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Failed to post GitHub comment for {Repo}#{Pr}", request.RepoFullName, request.PrNumber);
        }
    }

    private static string BuildDiffChunk(IEnumerable<PrFile> files)
        => string.Join("\n\n", files.Select(f => $"--- {f.Filename}\n{f.Patch}"));

    private static bool IsBinaryFile(PrFile file)
        => file.Patch is null && (file.Additions == 0 && file.Deletions == 0);

    private static bool IsGeneratedFile(string filename)
        => filename.EndsWith(".g.cs", StringComparison.OrdinalIgnoreCase)
        || filename.EndsWith(".designer.cs", StringComparison.OrdinalIgnoreCase)
        || filename.Contains("obj/", StringComparison.OrdinalIgnoreCase)
        || filename.Contains(".generated.", StringComparison.OrdinalIgnoreCase);

    private static List<PrFile> ParseDiffToFiles(string diffContent)
    {
        return DiffParser.Parse(diffContent);
    }
}

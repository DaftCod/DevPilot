using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using DevPilot.Application.Commands;
using DevPilot.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace DevPilot.Api.Webhooks;

public static class WebhookEndpointExtensions
{
    public static IEndpointRouteBuilder MapWebhookEndpoints(this IEndpointRouteBuilder app)
    {
        /// <summary>Receive GitHub pull_request webhook events.</summary>
        app.MapPost("/webhooks/github", async (
            HttpRequest request,
            [FromServices] IReviewQueue queue,
            [FromServices] IConfiguration config,
            CancellationToken ct) =>
        {
            request.EnableBuffering();
            var body = await new StreamReader(request.Body).ReadToEndAsync(ct);
            request.Body.Position = 0;

            var secret = config["GitHub:WebhookSecret"] ?? string.Empty;
            if (!VerifySignature(body, secret, request.Headers["X-Hub-Signature-256"].ToString()))
                return Results.Unauthorized();

            var eventType = request.Headers["X-GitHub-Event"].ToString();
            if (eventType != "pull_request")
                return Results.Ok(new { message = "Event ignored" });

            var payload = JsonSerializer.Deserialize<GitHubPrPayload>(body,
                new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower });

            if (payload is null)
                return Results.BadRequest("Invalid payload");

            var action = payload.Action;
            if (action is not ("opened" or "synchronize" or "reopened"))
                return Results.Ok(new { message = $"Action '{action}' ignored" });

            var command = new ReviewPullRequestCommand(
                payload.Repository.FullName,
                payload.PullRequest.Number,
                payload.PullRequest.Head.Sha,
                IdempotencyKey: $"github-{payload.Repository.FullName}-{payload.PullRequest.Number}-{payload.PullRequest.Head.Sha}");

            await queue.EnqueueAsync(command, ct);
            return Results.Accepted(value: new { queued = true });
        })
        .WithName("GitHubWebhook")
        .WithTags("Webhooks")
        .WithSummary("GitHub pull_request webhook receiver");

        return app;
    }

    private static bool VerifySignature(string body, string secret, string signature)
    {
        if (string.IsNullOrEmpty(secret) || string.IsNullOrEmpty(signature)) return false;
        if (!signature.StartsWith("sha256=", StringComparison.OrdinalIgnoreCase)) return false;

        var expectedHash = signature[7..];
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
        var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(body));
        var computedHash = Convert.ToHexString(hash).ToLowerInvariant();
        return CryptographicOperations.FixedTimeEquals(
            Encoding.ASCII.GetBytes(computedHash),
            Encoding.ASCII.GetBytes(expectedHash));
    }
}

internal record GitHubPrPayload(
    string Action,
    GitHubPullRequest PullRequest,
    GitHubRepository Repository);

internal record GitHubPullRequest(int Number, GitHubCommitRef Head);
internal record GitHubCommitRef(string Sha);
internal record GitHubRepository(string FullName);

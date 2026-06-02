using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using DevPilot.Tests.Integration.Fixtures;
using FluentAssertions;
using WireMock.RequestBuilders;
using WireMock.ResponseBuilders;

namespace DevPilot.Tests.Integration;

[Collection("Integration")]
public class WebhookControllerTests(IntegrationTestFixture fixture) : IClassFixture<IntegrationTestFixture>
{
    private const string WebhookSecret = "test-secret";

    [Fact]
    public async Task ValidSignature_PullRequest_Returns202()
    {
        var payload = BuildPayload("opened", "owner/repo", 1, new string('a', 40));
        var signature = ComputeSignature(payload);

        using var request = new HttpRequestMessage(HttpMethod.Post, "/webhooks/github")
        {
            Content = new StringContent(payload, Encoding.UTF8, "application/json")
        };
        request.Headers.Add("X-Hub-Signature-256", $"sha256={signature}");
        request.Headers.Add("X-GitHub-Event", "pull_request");

        var response = await fixture.Client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.Accepted);
    }

    [Fact]
    public async Task InvalidSignature_Returns401()
    {
        var payload = BuildPayload("opened", "owner/repo", 2, new string('b', 40));

        using var request = new HttpRequestMessage(HttpMethod.Post, "/webhooks/github")
        {
            Content = new StringContent(payload, Encoding.UTF8, "application/json")
        };
        request.Headers.Add("X-Hub-Signature-256", "sha256=invalidsignature");
        request.Headers.Add("X-GitHub-Event", "pull_request");

        var response = await fixture.Client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task WrongEventType_Push_Returns200WithNoReview()
    {
        var payload = """{"ref":"refs/heads/main","commits":[]}""";
        var signature = ComputeSignature(payload);

        using var request = new HttpRequestMessage(HttpMethod.Post, "/webhooks/github")
        {
            Content = new StringContent(payload, Encoding.UTF8, "application/json")
        };
        request.Headers.Add("X-Hub-Signature-256", $"sha256={signature}");
        request.Headers.Add("X-GitHub-Event", "push");

        var response = await fixture.Client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    private static string BuildPayload(string action, string repo, int prNumber, string sha) =>
        JsonSerializer.Serialize(new
        {
            action,
            pull_request = new { number = prNumber, head = new { sha } },
            repository = new { full_name = repo }
        });

    private static string ComputeSignature(string payload)
    {
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(WebhookSecret));
        var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(payload));
        return Convert.ToHexString(hash).ToLowerInvariant();
    }
}

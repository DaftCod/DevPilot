using DevPilot.Application.Commands;
using DevPilot.Application.Interfaces;
using DevPilot.Domain.Enums;
using DevPilot.Infrastructure.Persistence;
using DevPilot.Tests.Integration.Fixtures;
using FluentAssertions;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using WireMock.RequestBuilders;
using WireMock.ResponseBuilders;

namespace DevPilot.Tests.Integration;

[Collection("Integration")]
public class PollyRetryTests(IntegrationTestFixture fixture) : IClassFixture<IntegrationTestFixture>
{
    [Fact]
    public async Task AnthropicReturns429Twice_ThenSucceeds_ReviewCompletes()
    {
        var sha = new string('d', 40);
        var callCount = 0;

        fixture.WireMock
            .Given(Request.Create().WithPath($"/repos/owner/repo/pulls/4/files").UsingGet())
            .RespondWith(Response.Create()
                .WithStatusCode(200)
                .WithHeader("Content-Type", "application/json")
                .WithBody("""[{"filename":"src/X.cs","patch":"@@ -1 +1 @@\n+x","status":"modified","additions":1,"deletions":0,"changes":1}]"""));

        fixture.WireMock
            .Given(Request.Create().WithPath("/v1/messages").UsingPost())
            .RespondWith(Response.Create()
                .WithStatusCode(200)
                .WithHeader("Content-Type", "application/json")
                .WithBodyAsJson(new Func<object>(() =>
                {
                    callCount++;
                    if (callCount <= 2)
                        return new { error = new { type = "rate_limit_error", message = "rate limited" } };

                    return new
                    {
                        id = "msg_ok",
                        type = "message",
                        role = "assistant",
                        content = new[]
                        {
                            new
                            {
                                type = "tool_use",
                                id = "toolu_ok",
                                name = "submit_review",
                                input = new { summary = "OK", overall_score = 90, findings = Array.Empty<object>() }
                            }
                        },
                        model = "claude-sonnet-4-6",
                        stop_reason = "tool_use"
                    };
                })()));

        using var scope = fixture.Factory.Services.CreateScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

        var command = new ReviewPullRequestCommand("owner/repo", 4, sha);
        var reviewId = await mediator.Send(command);

        await Task.Delay(5000);

        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var review = await db.Reviews.FindAsync(reviewId);

        review!.Status.Should().Be(ReviewStatus.Completed);
        callCount.Should().Be(3, "Polly should retry twice before succeeding");
    }
}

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
public class ReviewPipelineTests(IntegrationTestFixture fixture) : IClassFixture<IntegrationTestFixture>
{
    [Fact]
    public async Task FullPipeline_MockedDependencies_CompletesWithFindings()
    {
        var sha = new string('c', 40);

        fixture.WireMock
            .Given(Request.Create().WithPath($"/repos/owner/repo/pulls/3/files").UsingGet())
            .RespondWith(Response.Create()
                .WithStatusCode(200)
                .WithHeader("Content-Type", "application/json")
                .WithBody("""
                    [
                      {"filename":"src/A.cs","patch":"@@ -1 +1,2 @@\n+// added\n existing","status":"modified","additions":1,"deletions":0,"changes":1},
                      {"filename":"src/B.cs","patch":"@@ -5 +5,2 @@\n+// new","status":"added","additions":1,"deletions":0,"changes":1},
                      {"filename":"src/C.cs","patch":"@@ -10 +10 @@\n-old","status":"modified","additions":0,"deletions":1,"changes":1}
                    ]
                    """));

        fixture.WireMock
            .Given(Request.Create().WithPath("/v1/messages").UsingPost())
            .RespondWith(Response.Create()
                .WithStatusCode(200)
                .WithHeader("Content-Type", "application/json")
                .WithBody("""
                    {
                      "id": "msg_test",
                      "type": "message",
                      "role": "assistant",
                      "content": [{
                        "type": "tool_use",
                        "id": "toolu_1",
                        "name": "submit_review",
                        "input": {
                          "summary": "Found 2 issues.",
                          "overall_score": 75,
                          "findings": [
                            {"file":"src/A.cs","line":1,"category":"security","severity":"high","message":"Issue 1"},
                            {"file":"src/B.cs","line":5,"category":"performance","severity":"medium","message":"Issue 2"}
                          ]
                        }
                      }],
                      "model": "claude-sonnet-4-6",
                      "stop_reason": "tool_use"
                    }
                    """));

        using var scope = fixture.Factory.Services.CreateScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

        var command = new ReviewPullRequestCommand("owner/repo", 3, sha);
        var reviewId = await mediator.Send(command);

        await Task.Delay(500);

        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var review = await db.Reviews.FindAsync(reviewId);

        review.Should().NotBeNull();
        review!.Status.Should().Be(ReviewStatus.Completed);

        var findings = db.Findings.Where(f => f.ReviewId == reviewId).ToList();
        findings.Should().HaveCount(2);
    }
}

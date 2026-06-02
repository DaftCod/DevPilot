using DevPilot.Application.Commands;
using DevPilot.Domain.Entities;
using DevPilot.Infrastructure.Persistence;
using DevPilot.Tests.Integration.Fixtures;
using FluentAssertions;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using WireMock.RequestBuilders;
using WireMock.ResponseBuilders;

namespace DevPilot.Tests.Integration;

[Collection("Integration")]
public class GitHubCommentTests(IntegrationTestFixture fixture) : IClassFixture<IntegrationTestFixture>
{
    [Fact]
    public async Task AutoComment_Enabled_PostsReviewCommentToGitHub()
    {
        var sha = new string('e', 40);

        using (var scope = fixture.Factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.RepositoryConfigs.Add(RepositoryConfig.Create("owner/comment-repo", 999, autoComment: true));
            await db.SaveChangesAsync();
        }

        fixture.WireMock
            .Given(Request.Create().WithPath("/repos/owner/comment-repo/pulls/5/files").UsingGet())
            .RespondWith(Response.Create()
                .WithStatusCode(200)
                .WithHeader("Content-Type", "application/json")
                .WithBody("""[{"filename":"src/Z.cs","patch":"@@ -1 +1 @@\n+z","status":"modified","additions":1,"deletions":0,"changes":1}]"""));

        fixture.WireMock
            .Given(Request.Create().WithPath("/v1/messages").UsingPost())
            .RespondWith(Response.Create()
                .WithStatusCode(200)
                .WithHeader("Content-Type", "application/json")
                .WithBody("""
                    {
                      "id":"msg_c","type":"message","role":"assistant",
                      "content":[{
                        "type":"tool_use","id":"toolu_c","name":"submit_review",
                        "input":{"summary":"All good here.","overall_score":95,"findings":[]}
                      }],
                      "model":"claude-sonnet-4-6","stop_reason":"tool_use"
                    }
                    """));

        fixture.WireMock
            .Given(Request.Create().WithPath("/repos/owner/comment-repo/pulls/5/reviews").UsingPost())
            .RespondWith(Response.Create().WithStatusCode(200).WithBody("{}"));

        using var scope2 = fixture.Factory.Services.CreateScope();
        var mediator = scope2.ServiceProvider.GetRequiredService<IMediator>();
        await mediator.Send(new ReviewPullRequestCommand("owner/comment-repo", 5, sha));

        await Task.Delay(2000);

        var commentRequests = fixture.WireMock.LogEntries
            .Where(e => e.RequestMessage.Path == "/repos/owner/comment-repo/pulls/5/reviews"
                     && e.RequestMessage.Method == "POST")
            .ToList();

        commentRequests.Should().HaveCountGreaterThanOrEqualTo(1, "AutoComment should trigger a PR review comment");

        var body = commentRequests[0].RequestMessage.Body;
        body.Should().Contain("All good here.");
    }
}

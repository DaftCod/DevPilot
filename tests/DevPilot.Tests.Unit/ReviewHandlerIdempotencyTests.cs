using DevPilot.Application.Commands;
using DevPilot.Application.DTOs;
using DevPilot.Application.Interfaces;
using DevPilot.Application.Notifications;
using DevPilot.Domain.Entities;
using DevPilot.Domain.Enums;
using FluentAssertions;
using MediatR;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace DevPilot.Tests.Unit;

public class ReviewHandlerIdempotencyTests
{
    private readonly Mock<IReviewRepository> _reviewRepo = new();
    private readonly Mock<IRepositoryConfigRepository> _configRepo = new();
    private readonly Mock<IAnthropicReviewService> _anthropic = new();
    private readonly Mock<IGitHubApi> _gitHub = new();
    private readonly Mock<IMediator> _mediator = new();

    private ReviewPullRequestCommandHandler CreateHandler()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ReviewWorker:MaxDiffLines"] = "4000"
            })
            .Build();

        return new ReviewPullRequestCommandHandler(
            _reviewRepo.Object,
            _configRepo.Object,
            _anthropic.Object,
            _gitHub.Object,
            _mediator.Object,
            config,
            NullLogger<ReviewPullRequestCommandHandler>.Instance);
    }

    [Fact]
    public async Task Handle_ExistingReview_ReturnsCachedIdWithoutCallingAnthropic()
    {
        var existingId = Guid.NewGuid();
        var existing = Review.Create("owner/repo", 42, new string('a', 40));
        var idField = typeof(Review).GetField("<Id>k__BackingField",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!;
        idField.SetValue(existing, existingId);

        _reviewRepo.Setup(r => r.FindAsync("owner/repo", 42, new string('a', 40), It.IsAny<CancellationToken>()))
            .ReturnsAsync(existing);

        var handler = CreateHandler();
        var command = new ReviewPullRequestCommand("owner/repo", 42, new string('a', 40));

        var result = await handler.Handle(command, CancellationToken.None);

        result.Should().Be(existingId);
        _anthropic.Verify(a => a.ReviewAsync(It.IsAny<string>(), It.IsAny<RepoContext>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_SameCommandTwice_SecondCallReturnsExistingReview()
    {
        var capturedReview = (Review?)null;

        _reviewRepo.Setup(r => r.FindAsync(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => capturedReview);
        _reviewRepo.Setup(r => r.AddAsync(It.IsAny<Review>(), It.IsAny<CancellationToken>()))
            .Callback<Review, CancellationToken>((r, _) => capturedReview = r);
        _reviewRepo.Setup(r => r.SaveChangesAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        _gitHub.Setup(g => g.GetPullFilesAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        _anthropic.Setup(a => a.ReviewAsync(It.IsAny<string>(), It.IsAny<RepoContext>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ReviewResult("Summary", 80, []));

        _configRepo.Setup(c => c.FindAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((RepositoryConfig?)null);

        var handler = CreateHandler();
        var command = new ReviewPullRequestCommand("owner/repo", 1, new string('b', 40));

        var id1 = await handler.Handle(command, CancellationToken.None);
        var id2 = await handler.Handle(command, CancellationToken.None);

        id1.Should().Be(id2, "second call should return same review");
        _anthropic.Verify(a => a.ReviewAsync(It.IsAny<string>(), It.IsAny<RepoContext>(), It.IsAny<CancellationToken>()), Times.Once);
    }
}

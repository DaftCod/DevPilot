using DevPilot.Application.Commands;
using DevPilot.Application.Interfaces;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace DevPilot.Api.Endpoints;

public static class ReviewEndpointExtensions
{
    public static IEndpointRouteBuilder MapReviewEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/reviews").WithTags("Reviews");

        /// <summary>Upload a unified diff file for review.</summary>
        group.MapPost("/upload", async (
            IFormFile file,
            [FromServices] IReviewQueue queue,
            [FromServices] IMediator mediator,
            CancellationToken ct) =>
        {
            if (file is null || file.Length == 0)
                return Results.BadRequest("No file provided.");

            var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (ext is not (".diff" or ".patch"))
                return Results.BadRequest("Only .diff and .patch files are accepted.");

            using var reader = new StreamReader(file.OpenReadStream());
            var diffContent = await reader.ReadToEndAsync(ct);

            var command = new ReviewPullRequestCommand(
                "manual/upload",
                0,
                Guid.NewGuid().ToString("N")[..40],
                DiffContent: diffContent);

            await queue.EnqueueAsync(command, ct);
            return Results.Accepted(value: new { queued = true });
        })
        .WithName("UploadDiff")
        .WithSummary("Upload a .diff or .patch file for AI review")
        .DisableAntiforgery();

        /// <summary>List recent reviews.</summary>
        group.MapGet("/", async (
            [FromServices] IReviewRepository repo,
            [FromQuery] int skip = 0,
            [FromQuery] int take = 50,
            CancellationToken ct = default) =>
        {
            var reviews = await repo.ListAsync(skip, take, ct);
            return Results.Ok(reviews);
        })
        .WithName("ListReviews")
        .WithSummary("Get paginated list of reviews");

        /// <summary>Get a specific review by ID.</summary>
        group.MapGet("/{id:guid}", async (
            Guid id,
            [FromServices] IReviewRepository repo,
            CancellationToken ct) =>
        {
            var review = await repo.GetByIdAsync(id, ct);
            return review is null ? Results.NotFound() : Results.Ok(review);
        })
        .WithName("GetReview")
        .WithSummary("Get a review by ID");

        return app;
    }
}

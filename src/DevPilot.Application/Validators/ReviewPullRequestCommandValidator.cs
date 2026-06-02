using DevPilot.Application.Commands;
using FluentValidation;

namespace DevPilot.Application.Validators;

public class ReviewPullRequestCommandValidator : AbstractValidator<ReviewPullRequestCommand>
{
    public ReviewPullRequestCommandValidator()
    {
        RuleFor(x => x.RepoFullName)
            .NotEmpty()
            .Matches(@"^[\w\-]+/[\w\-\.]+$")
            .WithMessage("RepoFullName must be in 'owner/repo' format.");

        RuleFor(x => x.PrNumber)
            .GreaterThan(0);

        RuleFor(x => x.CommitSha)
            .NotEmpty()
            .Length(40)
            .Matches(@"^[0-9a-f]+$")
            .When(x => x.DiffContent is null);
    }
}

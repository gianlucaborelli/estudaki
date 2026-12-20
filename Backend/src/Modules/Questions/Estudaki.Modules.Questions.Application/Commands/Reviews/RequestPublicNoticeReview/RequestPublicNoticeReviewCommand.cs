using Estudaki.Commons.Core.CQRS;
using FluentValidation;
using MongoDB.Bson;

namespace Estudaki.Modules.Questions.Application.Commands.Reviews.RequestPublicNoticeReview;

/// <summary>
/// Asks the AI review of every question of a public notice. With <see cref="DryRun"/> nothing is
/// created: only the counts for the confirmation dialog are returned (FR-001a).
/// </summary>
public sealed record RequestPublicNoticeReviewCommand(string PublicNoticeId, string RequestedBy, bool DryRun)
    : ICommand<RequestPublicNoticeReviewResult>;

/// <summary>Counts of the request. <see cref="Found"/> is false when the public notice does not exist.</summary>
public sealed record RequestPublicNoticeReviewResult(bool Found, int Total, int Sent, int SkippedInProgress, int FailedToSend)
{
    public static RequestPublicNoticeReviewResult NotFound { get; } = new(false, 0, 0, 0, 0);
}

public sealed class RequestPublicNoticeReviewCommandValidator : AbstractValidator<RequestPublicNoticeReviewCommand>
{
    public RequestPublicNoticeReviewCommandValidator()
    {
        RuleFor(x => x.PublicNoticeId)
            .NotEmpty().WithMessage("Public notice id is required.")
            .Must(id => ObjectId.TryParse(id, out _)).WithMessage("Public notice id is invalid.");
        RuleFor(x => x.RequestedBy).NotEmpty().MaximumLength(120).WithMessage("Requester is required.");
    }
}

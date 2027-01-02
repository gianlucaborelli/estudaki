using Estudaki.Commons.Core.CQRS;
using Estudaki.Commons.Core.Errors;
using Estudaki.Modules.Questions.Application.Errors;
using Estudaki.Modules.Questions.Application.Validation;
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
            .NotEmpty().WithLocalizedMessage(QuestionMessages.PublicNoticeRequired)
            .Must(id => ObjectId.TryParse(id, out _)).WithLocalizedMessage(QuestionMessages.PublicNoticeInvalid);
        RuleFor(x => x.RequestedBy).Must(value => value.IsFilled(120)).WithLocalizedMessage(QuestionMessages.RequesterInvalid);
    }
}

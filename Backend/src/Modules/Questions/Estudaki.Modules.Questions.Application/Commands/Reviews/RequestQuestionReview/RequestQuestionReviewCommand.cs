using Estudaki.Commons.Core.CQRS;
using FluentValidation;

namespace Estudaki.Modules.Questions.Application.Commands.Reviews.RequestQuestionReview;

/// <summary>Asks the AI review of one question (US3).</summary>
public sealed record RequestQuestionReviewCommand(string QuestionId, string RequestedBy) : ICommand<RequestQuestionReviewResult>;

public enum RequestQuestionReviewError
{
    QuestionNotFound,
    AlreadyInProgress
}

/// <summary>The created review (<c>Failed</c> when it could not be published), or the error.</summary>
public sealed record RequestQuestionReviewResult(Guid? ReviewId, string? Status, RequestQuestionReviewError? Error)
{
    public static RequestQuestionReviewResult Fail(RequestQuestionReviewError error) => new(null, null, error);
}

public sealed class RequestQuestionReviewCommandValidator : AbstractValidator<RequestQuestionReviewCommand>
{
    public RequestQuestionReviewCommandValidator()
    {
        RuleFor(x => x.QuestionId).NotEmpty().MaximumLength(64).WithMessage("Question id is required.");
        RuleFor(x => x.RequestedBy).NotEmpty().MaximumLength(120).WithMessage("Requester is required.");
    }
}

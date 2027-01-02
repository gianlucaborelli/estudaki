using Estudaki.Commons.Core.CQRS;
using Estudaki.Commons.Core.Errors;
using Estudaki.Modules.Questions.Application.Errors;
using Estudaki.Modules.Questions.Application.Validation;
using FluentValidation;

namespace Estudaki.Modules.Questions.Application.Commands.Reviews.RequestQuestionReview;

/// <summary>Asks the AI review of one question (US3).</summary>
public sealed record RequestQuestionReviewCommand(string QuestionId, string RequestedBy) : ICommand<RequestQuestionReviewResult>;

public enum RequestQuestionReviewError
{
    QuestionNotFound,
    AlreadyInProgress
}

public static class RequestQuestionReviewErrorExtensions
{
    public static ErrorDefinition ToError(this RequestQuestionReviewError error) => error switch
    {
        RequestQuestionReviewError.QuestionNotFound => QuestionErrors.QuestionNotFound,
        RequestQuestionReviewError.AlreadyInProgress => QuestionErrors.ReviewAlreadyInProgress,
        _ => throw new ArgumentOutOfRangeException(nameof(error), error, null)
    };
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
        RuleFor(x => x.QuestionId).Must(value => value.IsFilled(64)).WithLocalizedMessage(QuestionMessages.QuestionRequired);
        RuleFor(x => x.RequestedBy).Must(value => value.IsFilled(120)).WithLocalizedMessage(QuestionMessages.RequesterInvalid);
    }
}

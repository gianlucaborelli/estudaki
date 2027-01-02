using Estudaki.Commons.Core.CQRS;
using Estudaki.Commons.Core.Errors;
using Estudaki.Modules.Questions.Application.Duplicates;
using Estudaki.Modules.Questions.Application.Errors;
using Estudaki.Modules.Questions.Application.Validation;
using FluentValidation;

namespace Estudaki.Modules.Questions.Application.Commands;

/// <summary>
/// Turns copies of a question into the kept one, linked to every exam of the group, and removes the
/// others (#48). <see cref="ConfirmedPublishedQuestionIds"/> are the published questions the person
/// agreed to remove.
/// </summary>
public sealed record UnifyQuestionCommand(
    string PublicNoticeId,
    string KeptQuestionId,
    IReadOnlyList<QuestionToUnify> Questions,
    IReadOnlyList<string> ConfirmedPublishedQuestionIds,
    string RequestedBy) : ICommand<UnifyQuestionResult>;

/// <summary>A question of the group and the hash of the text the person checked.</summary>
public sealed record QuestionToUnify(string QuestionId, string ContentHash);

/// <summary>The unified question, or the error with the questions that caused it.</summary>
public sealed record UnifyQuestionResult(
    string QuestionId, int ExamCount, int RemovedCount, QuestionUnificationError? Error, IReadOnlyList<string> QuestionIds)
{
    public static UnifyQuestionResult Unified(string questionId, int examCount, int removedCount)
        => new(questionId, examCount, removedCount, null, []);

    public static UnifyQuestionResult Fail(QuestionUnificationError error, IReadOnlyList<string>? questionIds = null)
        => new(string.Empty, 0, 0, error, questionIds ?? []);
}

public sealed class UnifyQuestionCommandValidator : AbstractValidator<UnifyQuestionCommand>
{
    public UnifyQuestionCommandValidator()
    {
        RuleFor(x => x.PublicNoticeId).Must(value => value.IsFilled(64)).WithLocalizedMessage(QuestionMessages.PublicNoticeRequired);
        RuleFor(x => x.RequestedBy).NotEmpty().WithLocalizedMessage(QuestionMessages.RequesterInvalid);
        RuleFor(x => x.Questions)
            .Must(questions => QuestionGroupRules.IsValidGroup(questions.Select(question => question.QuestionId).ToList()))
            .WithLocalizedMessage(QuestionMessages.GroupSizeInvalid, QuestionGroupRules.MaximumQuestions);
        RuleForEach(x => x.Questions).Must(question => !string.IsNullOrWhiteSpace(question.ContentHash))
            .WithLocalizedMessage(QuestionMessages.ContentHashRequired);
        RuleFor(x => x.KeptQuestionId)
            .Must((command, id) => command.Questions.Any(question => question.QuestionId == id))
            .WithLocalizedMessage(QuestionMessages.KeptQuestionInvalid);
    }
}

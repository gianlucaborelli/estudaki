using Estudaki.Commons.Core.CQRS;
using Estudaki.Modules.Questions.Application.Duplicates;
using FluentValidation;

namespace Estudaki.Modules.Questions.Application.Queries.CompareDuplicateQuestions;

/// <summary>Differences of each question of a group against the reference one.</summary>
public sealed record CompareDuplicateQuestionsQuery(string PublicNoticeId, string ReferenceQuestionId, IReadOnlyList<string> QuestionIds)
    : IQuery<CompareDuplicateQuestionsResult>;

public sealed record CompareDuplicateQuestionsResult(
    IReadOnlyList<QuestionComparison> Questions,
    QuestionUnificationError? Error,
    IReadOnlyList<string> ErrorQuestionIds);

public sealed record QuestionComparison(
    string QuestionId,
    string ContentHash,
    TextComparison Statement,
    IReadOnlyList<AlternativeComparison> Alternatives);

/// <summary>Plain text split in parts, with <c>[imagem]</c> in the place of each image of the question.</summary>
public sealed record TextComparison(IReadOnlyList<TextPart> Parts, IReadOnlyList<string> Images);

public sealed record AlternativeComparison(string? ReferenceOption, string? Option, IReadOnlyList<TextPart> Parts, IReadOnlyList<string> Images);

/// <summary><c>removed</c> only exists in the reference and <c>inserted</c> only in the question.</summary>
public sealed record TextPart(string Kind, string Text)
{
    public const string Equal = "equal";
    public const string Removed = "removed";
    public const string Inserted = "inserted";
}

public sealed class CompareDuplicateQuestionsQueryValidator : AbstractValidator<CompareDuplicateQuestionsQuery>
{
    public CompareDuplicateQuestionsQueryValidator()
    {
        RuleFor(x => x.PublicNoticeId).NotEmpty().MaximumLength(64).WithMessage("Public notice id is required.");
        RuleFor(x => x.QuestionIds).Must(QuestionGroupRules.IsValidGroup)
            .WithMessage($"Between 2 and {QuestionGroupRules.MaximumQuestions} distinct question ids are required.");
        RuleFor(x => x.ReferenceQuestionId).Must((query, id) => query.QuestionIds.Contains(id))
            .WithMessage("The reference question must be in the group.");
    }
}

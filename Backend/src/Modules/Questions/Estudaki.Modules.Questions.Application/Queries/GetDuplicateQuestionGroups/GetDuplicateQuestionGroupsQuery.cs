using Estudaki.Commons.Core.CQRS;
using FluentValidation;

namespace Estudaki.Modules.Questions.Application.Queries.GetDuplicateQuestionGroups;

/// <summary>Probable copies of the same question among the exams of a public notice. Null when the notice does not exist.</summary>
public sealed record GetDuplicateQuestionGroupsQuery(string PublicNoticeId, int MinimumSimilarity = GetDuplicateQuestionGroupsQuery.DefaultSimilarity)
    : IQuery<DuplicateQuestionGroupsResult?>
{
    public const int DefaultSimilarity = 90;
}

public sealed record DuplicateQuestionGroupsResult(int MinimumSimilarity, int QuestionCount, IReadOnlyList<DuplicateQuestionGroupDto> Groups);

/// <summary><see cref="Excerpt"/> is the beginning of the statement, to tell the groups apart.</summary>
public sealed record DuplicateQuestionGroupDto(
    int Similarity,
    string Excerpt,
    bool AlternativeOrderDiffers,
    IReadOnlyList<string> InvertedMeaningWords,
    IReadOnlyList<DuplicateQuestionDto> Questions);

public sealed record DuplicateQuestionDto(string QuestionId, bool IsPublished, string ContentHash, IReadOnlyList<DuplicateQuestionExam> Exams);

public sealed record DuplicateQuestionExam(string ExamId, int QuestionNumber);

public sealed class GetDuplicateQuestionGroupsQueryValidator : AbstractValidator<GetDuplicateQuestionGroupsQuery>
{
    private static readonly int[] Levels = [75, 80, 85, 90, 95];

    public GetDuplicateQuestionGroupsQueryValidator()
    {
        RuleFor(x => x.PublicNoticeId).NotEmpty().MaximumLength(64).WithMessage("Public notice id is required.");
        RuleFor(x => x.MinimumSimilarity).Must(Levels.Contains)
            .WithMessage($"Minimum similarity must be one of: {string.Join(", ", Levels)}.");
    }
}

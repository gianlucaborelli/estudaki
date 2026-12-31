using Estudaki.Commons.Core.CQRS;
using Estudaki.Modules.Questions.Application.Duplicates;
using Estudaki.Modules.Questions.Domain.Duplicates;
using Estudaki.Modules.Questions.Domain.Entities;
using Estudaki.Modules.Questions.Domain.Repositories;
using Estudaki.Modules.Questions.Domain.Reviews;
using Estudaki.Modules.Questions.Domain.ValueObjects;
using FluentValidation;

namespace Estudaki.Modules.Questions.Application.Queries.CompareDuplicateQuestions;

public sealed class CompareDuplicateQuestionsQueryHandler(
    IValidator<CompareDuplicateQuestionsQuery> validator,
    IQuestionRepository questions,
    IPublicNoticeRepository publicNotices)
    : IQueryHandler<CompareDuplicateQuestionsQuery, CompareDuplicateQuestionsResult>
{
    public async Task<CompareDuplicateQuestionsResult> HandleAsync(CompareDuplicateQuestionsQuery query,
        CancellationToken cancellationToken = default)
    {
        await validator.ValidateAndThrowAsync(query, cancellationToken);

        if (await publicNotices.GetById(query.PublicNoticeId) is null)
            return new CompareDuplicateQuestionsResult([], QuestionUnificationError.PublicNoticeNotFound, []);

        var found = await questions.GetManyById([.. query.QuestionIds]);
        if (QuestionGroupRules.Check(query.QuestionIds, found, query.PublicNoticeId) is { } problem)
            return new CompareDuplicateQuestionsResult([], problem.Error, problem.QuestionIds);

        var byId = found.ToDictionary(question => question.Id);
        var reference = byId[query.ReferenceQuestionId];
        return new CompareDuplicateQuestionsResult(
            query.QuestionIds.Select(id => Compare(reference, byId[id])).ToList(), null, []);
    }

    private static QuestionComparison Compare(Question reference, Question other)
    {
        var (left, right) = (reference.Choices ?? [], other.Choices ?? []);
        var alternatives = AlternativeMatcher
            .Match(left.Select(choice => choice.Explanation).ToList(), right.Select(choice => choice.Explanation).ToList())
            .Select(pair =>
            {
                Choice? before = pair.Reference is { } i ? left[i] : null, after = pair.Other is { } j ? right[j] : null;
                return new AlternativeComparison(before?.Option, after?.Option,
                    Parts(before?.Explanation, after?.Explanation), QuestionTextNormalizer.ImageSources(after?.Explanation));
            })
            .ToList();

        return new QuestionComparison(other.Id, QuestionContentHash.Of(other),
            new TextComparison(Parts(reference.Statement, other.Statement), QuestionTextNormalizer.ImageSources(other.Statement)),
            alternatives);
    }

    private static List<TextPart> Parts(string? reference, string? other)
    {
        var before = QuestionTextNormalizer.PlainText(reference);
        var parts = new List<TextPart>();
        var position = 0;
        foreach (var change in QuestionReviewChanges.Split(before, QuestionTextNormalizer.PlainText(other)))
        {
            Add(TextPart.Equal, before[position..change.Start]);
            Add(TextPart.Removed, change.Removed);
            Add(TextPart.Inserted, change.Inserted);
            position = change.Start + change.Removed.Length;
        }

        Add(TextPart.Equal, before[position..]);
        return parts;

        void Add(string kind, string text)
        {
            if (text.Length > 0)
                parts.Add(new TextPart(kind, text));
        }
    }
}

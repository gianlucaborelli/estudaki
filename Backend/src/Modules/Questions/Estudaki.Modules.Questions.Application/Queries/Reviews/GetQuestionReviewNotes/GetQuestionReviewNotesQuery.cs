using Estudaki.Commons.Core.CQRS;
using Estudaki.Modules.Questions.Domain.Entities;
using Estudaki.Modules.Questions.Domain.Repositories;

namespace Estudaki.Modules.Questions.Application.Queries.Reviews.GetQuestionReviewNotes;

/// <summary>
/// Review notes of a question and of its support texts, most recent first (FR-037); null when the
/// question does not exist.
/// </summary>
public sealed record GetQuestionReviewNotesQuery(string QuestionId) : IQuery<IReadOnlyList<QuestionReviewNote>?>;

public sealed class GetQuestionReviewNotesQueryHandler(
    IQuestionRepository questions,
    IQuestionReviewNoteRepository notes) : IQueryHandler<GetQuestionReviewNotesQuery, IReadOnlyList<QuestionReviewNote>?>
{
    public async Task<IReadOnlyList<QuestionReviewNote>?> HandleAsync(GetQuestionReviewNotesQuery query,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(query.QuestionId))
            return null;
        var question = await questions.GetById(query.QuestionId);
        if (question is null)
            return null;

        return await notes.GetByTargetsAsync([question.Id], (question.QuestionSupports ?? []).Distinct().ToList(), cancellationToken);
    }
}

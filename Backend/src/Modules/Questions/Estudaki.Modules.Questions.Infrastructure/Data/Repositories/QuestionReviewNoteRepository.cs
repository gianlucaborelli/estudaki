using Estudaki.Modules.Questions.Domain.Entities;
using Estudaki.Modules.Questions.Domain.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Estudaki.Modules.Questions.Infrastructure.Data.Repositories;

public class QuestionReviewNoteRepository(QuestionsDbContext context) : IQuestionReviewNoteRepository
{
    public async Task<IReadOnlyList<QuestionReviewNote>> GetByTargetsAsync(
        IReadOnlyCollection<string> questionIds,
        IReadOnlyCollection<string> supportIds,
        CancellationToken cancellationToken = default)
    {
        if (questionIds.Count == 0 && supportIds.Count == 0)
            return [];

        var questions = questionIds.Distinct().ToList();
        var supports = supportIds.Distinct().ToList();
        return await context.QuestionReviewNotes.AsNoTracking()
            .Where(note => (note.TargetType == ReviewNoteTarget.Question && questions.Contains(note.TargetId))
                           || (note.TargetType == ReviewNoteTarget.QuestionSupport && supports.Contains(note.TargetId)))
            .OrderByDescending(note => note.CreatedAt)
            .ThenByDescending(note => note.Id)
            .ToListAsync(cancellationToken);
    }
}

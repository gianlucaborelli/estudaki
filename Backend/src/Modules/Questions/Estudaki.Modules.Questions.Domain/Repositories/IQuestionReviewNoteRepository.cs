using Estudaki.Modules.Questions.Domain.Entities;

namespace Estudaki.Modules.Questions.Domain.Repositories;

public interface IQuestionReviewNoteRepository
{
    /// <summary>
    /// The notes of the given questions and support texts, most recent first. New notes are saved
    /// with the decision (<see cref="IQuestionReviewRepository.SaveDecisionAsync"/>).
    /// </summary>
    Task<IReadOnlyList<QuestionReviewNote>> GetByTargetsAsync(
        IReadOnlyCollection<string> questionIds,
        IReadOnlyCollection<string> supportIds,
        CancellationToken cancellationToken = default);
}

using Estudaki.Modules.Analytics.Domain.Enums;

namespace Estudaki.Modules.Analytics.Domain.Repositories;

public interface IAnalyticsRepository
{
    Task<(Guid VisitorId, Guid SessionId)> CreateOrRetrieveVisitorSessionAsync(
        Guid visitorId,
        Guid? sessionId,
        CancellationToken cancellationToken = default);

    Task<bool> RegisterQuestionViewAsync(
        Guid sessionId,
        string questionId,
        QuestionViewContext context,
        CancellationToken cancellationToken = default);

    Task<bool> RegisterQuestionAttemptAsync(
        Guid sessionId,
        string questionId,
        string optionSelected,
        CancellationToken cancellationToken = default);
}

using Estudaki.Modules.Analytics.Domain.Enums;
using Estudaki.Modules.Analytics.Domain.ReadModels;

namespace Estudaki.Modules.Analytics.Domain.Repositories;

public interface IAnalyticsRepository
{
    Task<(Guid VisitorId, Guid SessionId)> CreateOrRetrieveVisitorSessionAsync(
        Guid visitorId,
        Guid? sessionId,
        CancellationToken cancellationToken = default);

    /// <summary>Renova a sessão se ainda estiver ativa. Devolve false se não existir ou tiver expirado.</summary>
    Task<bool> TouchSessionAsync(Guid sessionId, CancellationToken cancellationToken = default);

    /// <summary>Registra a visualização; sem sessão (null) ela é contada de forma anônima.</summary>
    Task RegisterQuestionViewAsync(
        Guid? sessionId,
        string questionId,
        QuestionViewContext context,
        CancellationToken cancellationToken = default);

    /// <summary>Registra a tentativa; sem sessão (null) ela é contada de forma anônima.</summary>
    Task RegisterQuestionAttemptAsync(
        Guid? sessionId,
        string questionId,
        string optionSelected,
        CancellationToken cancellationToken = default);

    Task<AnalyticsVisitsReadModel> GetVisitsAnalyticsAsync(
        AnalyticsRange range,
        CancellationToken cancellationToken = default);

    Task<AnalyticsQuestionsReadModel> GetQuestionsAnalyticsAsync(
        AnalyticsRange range,
        CancellationToken cancellationToken = default);
}

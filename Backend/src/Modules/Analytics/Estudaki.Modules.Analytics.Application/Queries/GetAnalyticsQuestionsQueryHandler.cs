using Estudaki.Commons.Core.CQRS;
using Estudaki.Modules.Analytics.Domain.ReadModels;
using Estudaki.Modules.Analytics.Domain.Repositories;

namespace Estudaki.Modules.Analytics.Application.Queries;

public sealed class GetAnalyticsQuestionsQueryHandler(IAnalyticsRepository repository)
    : IQueryHandler<GetAnalyticsQuestionsQuery, AnalyticsQuestionsReadModel>
{
    public Task<AnalyticsQuestionsReadModel> HandleAsync(
        GetAnalyticsQuestionsQuery query,
        CancellationToken cancellationToken = default)
        => repository.GetQuestionsAnalyticsAsync(query.From, query.To, cancellationToken);
}

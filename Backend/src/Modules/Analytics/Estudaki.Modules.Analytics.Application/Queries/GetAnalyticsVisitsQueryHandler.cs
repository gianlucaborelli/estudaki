using Estudaki.Commons.Core.CQRS;
using Estudaki.Modules.Analytics.Domain.ReadModels;
using Estudaki.Modules.Analytics.Domain.Repositories;

namespace Estudaki.Modules.Analytics.Application.Queries;

public sealed class GetAnalyticsVisitsQueryHandler(IAnalyticsRepository repository)
    : IQueryHandler<GetAnalyticsVisitsQuery, AnalyticsVisitsReadModel>
{
    public Task<AnalyticsVisitsReadModel> HandleAsync(
        GetAnalyticsVisitsQuery query,
        CancellationToken cancellationToken = default)
        => repository.GetVisitsAnalyticsAsync(query.From, query.To, cancellationToken);
}

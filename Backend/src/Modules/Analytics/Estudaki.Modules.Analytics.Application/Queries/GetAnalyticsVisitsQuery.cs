using Estudaki.Commons.Core.CQRS;
using Estudaki.Modules.Analytics.Domain.ReadModels;

namespace Estudaki.Modules.Analytics.Application.Queries;

public sealed record GetAnalyticsVisitsQuery(DateTime? From, DateTime? To)
    : IQuery<AnalyticsVisitsReadModel>;

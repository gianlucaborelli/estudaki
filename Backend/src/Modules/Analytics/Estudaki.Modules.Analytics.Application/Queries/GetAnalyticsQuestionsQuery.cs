using Estudaki.Commons.Core.CQRS;
using Estudaki.Modules.Analytics.Domain.ReadModels;

namespace Estudaki.Modules.Analytics.Application.Queries;

public sealed record GetAnalyticsQuestionsQuery(DateTime? From, DateTime? To)
    : IQuery<AnalyticsQuestionsReadModel>;

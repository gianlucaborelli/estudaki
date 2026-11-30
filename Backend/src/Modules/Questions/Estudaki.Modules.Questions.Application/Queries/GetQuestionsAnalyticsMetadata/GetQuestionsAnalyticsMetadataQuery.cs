using Estudaki.Commons.Core.CQRS;
using Estudaki.Modules.Questions.Application.DTOs;

namespace Estudaki.Modules.Questions.Application.Queries.GetQuestionsAnalyticsMetadata;

public sealed record GetQuestionsAnalyticsMetadataQuery(IReadOnlyCollection<string> QuestionIds)
    : IQuery<IReadOnlyList<QuestionAnalyticsMetadataDto>>;

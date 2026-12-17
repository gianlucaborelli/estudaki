using Estudaki.Commons.Core.CQRS;
using Estudaki.Modules.Analytics.Domain.ReadModels;

namespace Estudaki.Modules.Analytics.Application.Queries;

/// <param name="Range">Intervalo UTC criado por <see cref="Domain.Services.AnalyticsCalendar"/>.</param>
public sealed record GetAnalyticsQuestionsQuery(AnalyticsRange Range) : IQuery<AnalyticsQuestionsReadModel>;

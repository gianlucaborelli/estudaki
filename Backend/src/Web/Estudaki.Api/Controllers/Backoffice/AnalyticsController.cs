using Estudaki.Commons.Core.CQRS;
using Estudaki.Infrastructure.Crosscutting.Errors;
using Estudaki.Modules.Analytics.Application.Errors;
using Estudaki.Modules.Analytics.Application.Queries;
using Estudaki.Modules.Analytics.Domain.ReadModels;
using Estudaki.Modules.Analytics.Domain.Services;
using Estudaki.Modules.Questions.Application.DTOs;
using Estudaki.Modules.Questions.Application.Queries.GetQuestionsAnalyticsMetadata;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Estudaki.Api.Controllers.Backoffice;

[ApiController]
[Route("api/backoffice/analytics")]
[Authorize(Roles = "Admin,Backoffice")]
public sealed class AnalyticsController(IQueryDispatcher queryDispatcher) : ControllerBase
{
    [HttpGet("visits")]
    public async Task<ActionResult<AnalyticsVisitsResponse>> GetVisits(
        [FromQuery] AnalyticsPeriodRequest period,
        CancellationToken cancellationToken)
    {
        if (!AnalyticsCalendar.TryCreateRange(period.From, period.To, out var range))
            return this.Error(AnalyticsErrors.InvalidPeriod);

        var result = await queryDispatcher.DispatchAsync<GetAnalyticsVisitsQuery, AnalyticsVisitsReadModel>(
            new GetAnalyticsVisitsQuery(range),
            cancellationToken);

        return Ok(AnalyticsVisitsResponse.From(result));
    }

    [HttpGet("questions")]
    public async Task<ActionResult<AnalyticsQuestionsResponse>> GetQuestions(
        [FromQuery] AnalyticsPeriodRequest period,
        CancellationToken cancellationToken)
    {
        if (!AnalyticsCalendar.TryCreateRange(period.From, period.To, out var range))
            return this.Error(AnalyticsErrors.InvalidPeriod);

        var result = await queryDispatcher.DispatchAsync<GetAnalyticsQuestionsQuery, AnalyticsQuestionsReadModel>(
            new GetAnalyticsQuestionsQuery(range),
            cancellationToken);

        var rankings = result.TopViewed.Concat(result.TopAttempted)
            .Select(item => item.QuestionId)
            .Distinct()
            .ToArray();
        var metadata = rankings.Length == 0
            ? []
            : await queryDispatcher.DispatchAsync<
                GetQuestionsAnalyticsMetadataQuery,
                IReadOnlyList<QuestionAnalyticsMetadataDto>>(
                new GetQuestionsAnalyticsMetadataQuery(rankings),
                cancellationToken);
        var metadataById = metadata.ToDictionary(item => item.QuestionId);

        return Ok(AnalyticsQuestionsResponse.From(result, metadataById));
    }
}

/// <summary>Período em datas locais (horário de Brasília), ambas inclusivas.</summary>
public sealed class AnalyticsPeriodRequest
{
    public DateOnly? From { get; init; }
    public DateOnly? To { get; init; }
}

public sealed record AnalyticsDailyCountResponse(DateTime Date, int Count);

public sealed record AnalyticsSessionDistributionResponse(int SessionCount, int VisitorCount);

public sealed record AnalyticsVisitsResponse(
    int UniqueVisitors,
    int TotalSessions,
    int NewVisitors,
    int ReturningVisitors,
    double AverageSessionsPerVisitor,
    double ReturningVisitorPercentage,
    double AverageViewsPerSession,
    IReadOnlyList<AnalyticsDailyCountResponse> VisitorsByDay,
    IReadOnlyList<AnalyticsDailyCountResponse> SessionsByDay,
    IReadOnlyList<AnalyticsSessionDistributionResponse> SessionsPerVisitor)
{
    public static AnalyticsVisitsResponse From(AnalyticsVisitsReadModel model)
        => new(
            model.UniqueVisitors,
            model.TotalSessions,
            model.NewVisitors,
            model.ReturningVisitors,
            model.AverageSessionsPerVisitor,
            model.ReturningVisitorPercentage,
            model.AverageViewsPerSession,
            model.VisitorsByDay.Select(item => new AnalyticsDailyCountResponse(item.Date, item.Count)).ToList(),
            model.SessionsByDay.Select(item => new AnalyticsDailyCountResponse(item.Date, item.Count)).ToList(),
            model.SessionsPerVisitor
                .Select(item => new AnalyticsSessionDistributionResponse(item.SessionCount, item.VisitorCount))
                .ToList());
}

public sealed record AnalyticsQuestionRankingResponse(
    int Position,
    string QuestionId,
    int Count,
    int? Year,
    string? ExamCategory,
    string? ExaminerOrganization,
    string? ContractingOrganization,
    string? Area,
    IReadOnlyList<AnalyticsAnswerResponse>? Answers = null,
    int CorrectCount = 0,
    double CorrectPercentage = 0);

public sealed record AnalyticsAnswerResponse(string OptionSelected, int Count, bool IsCorrect);

public sealed record AnalyticsQuestionsResponse(
    int TotalViews,
    int SearchImpressions,
    int TotalAttempts,
    int DistinctViewedQuestions,
    int DistinctAttemptedQuestions,
    double InteractionRate,
    IReadOnlyList<AnalyticsDailyCountResponse> ViewsByDay,
    IReadOnlyList<AnalyticsDailyCountResponse> AttemptsByDay,
    IReadOnlyList<AnalyticsQuestionRankingResponse> TopViewed,
    IReadOnlyList<AnalyticsQuestionRankingResponse> TopAttempted)
{
    public static AnalyticsQuestionsResponse From(
        AnalyticsQuestionsReadModel model,
        IReadOnlyDictionary<string, QuestionAnalyticsMetadataDto> metadata)
        => new(
            model.TotalViews,
            model.SearchImpressions,
            model.TotalAttempts,
            model.DistinctViewedQuestions,
            model.DistinctAttemptedQuestions,
            model.InteractionRate,
            model.ViewsByDay.Select(item => new AnalyticsDailyCountResponse(item.Date, item.Count)).ToList(),
            model.AttemptsByDay.Select(item => new AnalyticsDailyCountResponse(item.Date, item.Count)).ToList(),
            CreateRankings(model.TopViewed, metadata),
            CreateRankings(model.TopAttempted, metadata, model.AnswerBreakdowns));

    private static IReadOnlyList<AnalyticsQuestionRankingResponse> CreateRankings(
        IReadOnlyList<AnalyticsQuestionRanking> rankings,
        IReadOnlyDictionary<string, QuestionAnalyticsMetadataDto> metadata,
        IReadOnlyList<AnalyticsQuestionAnswerBreakdown>? answerBreakdowns = null)
        => rankings.Select((item, index) =>
        {
            metadata.TryGetValue(item.QuestionId, out var question);
            var answers = answerBreakdowns?
                .Where(answer => answer.QuestionId == item.QuestionId)
                .Select(answer =>
                {
                    var correctChoice = question?.Choices.FirstOrDefault(choice =>
                        string.Equals(
                            choice.Option?.Trim(),
                            answer.OptionSelected.Trim(),
                            StringComparison.OrdinalIgnoreCase));
                    return new AnalyticsAnswerResponse(
                        answer.OptionSelected,
                        answer.Count,
                        correctChoice?.IsCorrect == true);
                })
                .ToList();
            var correctCount = answers?.Where(answer => answer.IsCorrect).Sum(answer => answer.Count) ?? 0;

            return new AnalyticsQuestionRankingResponse(
                index + 1,
                item.QuestionId,
                item.Count,
                question?.Year,
                question?.ExamCategory,
                question?.ExaminerOrganization,
                question?.ContractingOrganization,
                question?.MainArea,
                answers,
                correctCount,
                item.Count == 0 ? 0 : (double)correctCount / item.Count * 100);
        }).ToList();
}

namespace Estudaki.Modules.Analytics.Domain.ReadModels;

/// <summary>Intervalo UTC [StartUtc, EndUtc). HasStart é false quando o período não tem data inicial.</summary>
public sealed record AnalyticsRange(DateTime StartUtc, DateTime EndUtc, bool HasStart);

public sealed record AnalyticsDailyCount(DateTime Date, int Count);

public sealed record AnalyticsSessionDistribution(int SessionCount, int VisitorCount);

public sealed record AnalyticsVisitsReadModel(
    int UniqueVisitors,
    int TotalSessions,
    int NewVisitors,
    int ReturningVisitors,
    double AverageSessionsPerVisitor,
    double ReturningVisitorPercentage,
    double AverageViewsPerSession,
    IReadOnlyList<AnalyticsDailyCount> VisitorsByDay,
    IReadOnlyList<AnalyticsDailyCount> SessionsByDay,
    IReadOnlyList<AnalyticsSessionDistribution> SessionsPerVisitor);

public sealed record AnalyticsQuestionRanking(string QuestionId, int Count);

public sealed record AnalyticsQuestionAnswerBreakdown(
    string QuestionId,
    string OptionSelected,
    int Count);

public sealed record AnalyticsQuestionsReadModel(
    int TotalViews,
    int SearchImpressions,
    int TotalAttempts,
    int DistinctViewedQuestions,
    int DistinctAttemptedQuestions,
    double InteractionRate,
    IReadOnlyList<AnalyticsDailyCount> ViewsByDay,
    IReadOnlyList<AnalyticsDailyCount> AttemptsByDay,
    IReadOnlyList<AnalyticsQuestionAnswerBreakdown> AnswerBreakdowns,
    IReadOnlyList<AnalyticsQuestionRanking> TopViewed,
    IReadOnlyList<AnalyticsQuestionRanking> TopAttempted);

namespace Estudaki.Modules.Analytics.Domain.ReadModels;

public sealed record AnalyticsPeriod(DateTime? From, DateTime? To);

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
    int TotalAttempts,
    int DistinctViewedQuestions,
    int DistinctAttemptedQuestions,
    double InteractionRate,
    IReadOnlyList<AnalyticsDailyCount> ViewsByDay,
    IReadOnlyList<AnalyticsDailyCount> AttemptsByDay,
    IReadOnlyList<AnalyticsQuestionAnswerBreakdown> AnswerBreakdowns,
    IReadOnlyList<AnalyticsQuestionRanking> TopViewed,
    IReadOnlyList<AnalyticsQuestionRanking> TopAttempted);

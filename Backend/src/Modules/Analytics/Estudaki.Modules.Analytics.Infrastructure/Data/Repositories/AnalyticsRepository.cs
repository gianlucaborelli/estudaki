using Estudaki.Modules.Analytics.Domain.Entities;
using Estudaki.Modules.Analytics.Domain.Enums;
using Estudaki.Modules.Analytics.Domain.ReadModels;
using Estudaki.Modules.Analytics.Domain.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Estudaki.Modules.Analytics.Infrastructure.Data.Repositories;

public sealed class AnalyticsRepository(AnalyticsDbContext db) : IAnalyticsRepository
{
    private static readonly TimeSpan SessionTimeout = TimeSpan.FromMinutes(30);

    public async Task<(Guid VisitorId, Guid SessionId)> CreateOrRetrieveVisitorSessionAsync(
        Guid visitorId,
        Guid? sessionId,
        CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        await using var transaction = await db.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.Serializable, cancellationToken);
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT pg_advisory_xact_lock(hashtext({visitorId.ToString()}))",
            cancellationToken);

        var visitor = await db.AnonymousVisitors.SingleOrDefaultAsync(
            item => item.Id == visitorId, cancellationToken);

        if (visitor is null)
        {
            visitor = new AnonymousVisitor
            {
                Id = visitorId,
                CreatedAt = now,
                LastSeenAt = now
            };
            db.AnonymousVisitors.Add(visitor);
        }
        else
        {
            visitor.LastSeenAt = now;
        }

        var session = sessionId is Guid requestedSessionId
            ? await db.VisitorSessions.SingleOrDefaultAsync(
                item => item.Id == requestedSessionId && item.VisitorId == visitor.Id,
                cancellationToken)
            : null;

        session ??= await db.VisitorSessions.SingleOrDefaultAsync(
            item => item.VisitorId == visitor.Id &&
                   item.EndedAt == null &&
                   now - item.LastActivityAt <= SessionTimeout,
            cancellationToken);

        if (session is null || session.EndedAt is not null ||
            now - session.LastActivityAt > SessionTimeout)
        {
            if (session is not null)
                session.EndedAt = now;

            session = new VisitorSession
            {
                Id = Guid.NewGuid(),
                VisitorId = visitor.Id,
                StartedAt = now,
                LastActivityAt = now
            };
            db.VisitorSessions.Add(session);
        }
        else
        {
            session.LastActivityAt = now;
        }

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return (visitor.Id, session.Id);
    }

    public async Task<bool> RegisterQuestionViewAsync(
        Guid sessionId,
        string questionId,
        QuestionViewContext context,
        CancellationToken cancellationToken = default)
    {
        if (!await IsActiveSessionAsync(sessionId, cancellationToken))
            return false;

        db.QuestionViews.Add(new QuestionView
        {
            Id = Guid.NewGuid(),
            SessionId = sessionId,
            QuestionId = questionId,
            Context = context,
            CreatedAt = DateTime.UtcNow
        });

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            if (!await db.QuestionViews.AnyAsync(
                    view => view.SessionId == sessionId &&
                           view.QuestionId == questionId &&
                           view.Context == context,
                    cancellationToken))
                throw;
        }

        return true;
    }

    public async Task<bool> RegisterQuestionAttemptAsync(
        Guid sessionId,
        string questionId,
        string optionSelected,
        CancellationToken cancellationToken = default)
    {
        if (!await IsActiveSessionAsync(sessionId, cancellationToken))
            return false;

        db.QuestionAttempts.Add(new QuestionAttempt
        {
            Id = Guid.NewGuid(),
            SessionId = sessionId,
            QuestionId = questionId,
            OptionSelected = optionSelected,
            CreatedAt = DateTime.UtcNow
        });

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            if (!await db.QuestionAttempts.AnyAsync(
                    attempt => attempt.SessionId == sessionId && attempt.QuestionId == questionId,
                    cancellationToken))
                throw;
        }

        return true;
    }

    private Task<bool> IsActiveSessionAsync(Guid sessionId, CancellationToken cancellationToken)
        => db.VisitorSessions.AnyAsync(
            session => session.Id == sessionId &&
                       session.EndedAt == null &&
                       DateTime.UtcNow - session.LastActivityAt <= SessionTimeout,
            cancellationToken);

    public async Task<AnalyticsVisitsReadModel> GetVisitsAnalyticsAsync(
        DateTime? from,
        DateTime? to,
        CancellationToken cancellationToken = default)
    {
        var (start, end) = NormalizeRange(from, to);
        var sessions = db.VisitorSessions.AsNoTracking()
            .Where(session => session.StartedAt >= start && session.StartedAt < end);

        var visitorSessionCounts = await sessions
            .GroupBy(session => session.VisitorId)
            .Select(group => new
            {
                VisitorId = group.Key,
                SessionCount = group.Count()
            })
            .ToListAsync(cancellationToken);

        var uniqueVisitors = visitorSessionCounts.Count;
        var totalSessions = visitorSessionCounts.Sum(item => item.SessionCount);
        var newVisitors = await sessions
            .Where(session => session.Visitor.CreatedAt >= start && session.Visitor.CreatedAt < end)
            .Select(session => session.VisitorId)
            .Distinct()
            .CountAsync(cancellationToken);

        var returningVisitors = from.HasValue
            ? await sessions
                .Where(session => session.Visitor.Sessions.Any(previous =>
                    previous.StartedAt < start))
                .Select(session => session.VisitorId)
                .Distinct()
                .CountAsync(cancellationToken)
            : visitorSessionCounts.Count(item => item.SessionCount > 1);

        var sessionsByDayRaw = await sessions
            .GroupBy(session => session.StartedAt.Date)
            .Select(group => new { Date = group.Key, Count = group.Count() })
            .ToListAsync(cancellationToken);

        var sessionsByDay = sessionsByDayRaw
            .OrderBy(item => item.Date)
            .Select(item => new AnalyticsDailyCount(item.Date, item.Count))
            .ToList();

        var visitorsByDayRaw = await sessions
            .GroupBy(session => session.StartedAt.Date)
            .Select(group => new
            {
                Date = group.Key,
                Count = group.Select(session => session.VisitorId).Distinct().Count()
            })
            .ToListAsync(cancellationToken);

        var visitorsByDay = visitorsByDayRaw
            .OrderBy(item => item.Date)
            .Select(item => new AnalyticsDailyCount(item.Date, item.Count))
            .ToList();

        var viewsPerSession = await sessions
            .Select(session => session.QuestionViews.Count(view =>
                view.CreatedAt >= start && view.CreatedAt < end))
            .ToListAsync(cancellationToken);

        var sessionsPerVisitor = visitorSessionCounts
            .GroupBy(item => item.SessionCount)
            .Select(group => new AnalyticsSessionDistribution(group.Key, group.Count()))
            .OrderBy(item => item.SessionCount)
            .ToList();

        return new AnalyticsVisitsReadModel(
            uniqueVisitors,
            totalSessions,
            newVisitors,
            returningVisitors,
            uniqueVisitors == 0 ? 0 : (double)totalSessions / uniqueVisitors,
            uniqueVisitors == 0 ? 0 : (double)returningVisitors / uniqueVisitors * 100,
            viewsPerSession.Count == 0 ? 0 : viewsPerSession.Average(),
            visitorsByDay,
            sessionsByDay,
            sessionsPerVisitor);
    }

    public async Task<AnalyticsQuestionsReadModel> GetQuestionsAnalyticsAsync(
        DateTime? from,
        DateTime? to,
        CancellationToken cancellationToken = default)
    {
        var (start, end) = NormalizeRange(from, to);
        var views = db.QuestionViews.AsNoTracking()
            .Where(view => view.CreatedAt >= start && view.CreatedAt < end);
        var attempts = db.QuestionAttempts.AsNoTracking()
            .Where(attempt => attempt.CreatedAt >= start && attempt.CreatedAt < end);

        var totalViews = await views.CountAsync(cancellationToken);
        var totalAttempts = await attempts.CountAsync(cancellationToken);
        var distinctViewedQuestions = await views.Select(view => view.QuestionId)
            .Distinct()
            .CountAsync(cancellationToken);
        var distinctAttemptedQuestions = await attempts.Select(attempt => attempt.QuestionId)
            .Distinct()
            .CountAsync(cancellationToken);

        var viewedPairs = views
            .Select(view => new { view.SessionId, view.QuestionId })
            .Distinct();
        var attemptedPairs = attempts
            .Select(attempt => new { attempt.SessionId, attempt.QuestionId })
            .Distinct();
        var matchedPairs = await viewedPairs
            .Join(
                attemptedPairs,
                view => new { view.SessionId, view.QuestionId },
                attempt => new { attempt.SessionId, attempt.QuestionId },
                (_, _) => 1)
            .CountAsync(cancellationToken);
        var totalViewedPairs = await viewedPairs.CountAsync(cancellationToken);

        var viewsByDay = await views
            .GroupBy(view => view.CreatedAt.Date)
            .OrderBy(group => group.Key)
            .Select(group => new AnalyticsDailyCount(group.Key, group.Count()))
            .ToListAsync(cancellationToken);
        var attemptsByDay = await attempts
            .GroupBy(attempt => attempt.CreatedAt.Date)
            .OrderBy(group => group.Key)
            .Select(group => new AnalyticsDailyCount(group.Key, group.Count()))
            .ToListAsync(cancellationToken);

        var topViewed = await views
            .GroupBy(view => view.QuestionId)
            .OrderByDescending(group => group.Count())
            .ThenBy(group => group.Key)
            .Take(10)
            .Select(group => new AnalyticsQuestionRanking(group.Key, group.Count()))
            .ToListAsync(cancellationToken);
        var topAttempted = await attempts
            .GroupBy(attempt => attempt.QuestionId)
            .OrderByDescending(group => group.Count())
            .ThenBy(group => group.Key)
            .Take(10)
            .Select(group => new AnalyticsQuestionRanking(group.Key, group.Count()))
            .ToListAsync(cancellationToken);
        var topAttemptedQuestionIds = topAttempted.Select(item => item.QuestionId).ToArray();
        var answerBreakdowns = await attempts
            .Where(attempt => topAttemptedQuestionIds.Contains(attempt.QuestionId))
            .GroupBy(attempt => new { attempt.QuestionId, attempt.OptionSelected })
            .OrderBy(group => group.Key.QuestionId)
            .ThenByDescending(group => group.Count())
            .Select(group => new AnalyticsQuestionAnswerBreakdown(
                group.Key.QuestionId,
                group.Key.OptionSelected,
                group.Count()))
            .ToListAsync(cancellationToken);

        return new AnalyticsQuestionsReadModel(
            totalViews,
            totalAttempts,
            distinctViewedQuestions,
            distinctAttemptedQuestions,
            totalViewedPairs == 0 ? 0 : (double)matchedPairs / totalViewedPairs * 100,
            viewsByDay,
            attemptsByDay,
            answerBreakdowns,
            topViewed,
            topAttempted);
    }

    private static (DateTime Start, DateTime End) NormalizeRange(DateTime? from, DateTime? to)
    {
        var start = from?.Date ?? DateTime.MinValue;
        var end = to?.Date.AddDays(1) ?? DateTime.MaxValue;

        if (end <= start)
            throw new ArgumentException("The analytics period must have a positive duration.");

        return (DateTime.SpecifyKind(start, DateTimeKind.Utc),
            DateTime.SpecifyKind(end, DateTimeKind.Utc));
    }
}

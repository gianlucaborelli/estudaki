using Estudaki.Modules.Analytics.Domain.Entities;
using Estudaki.Modules.Analytics.Domain.Enums;
using Estudaki.Modules.Analytics.Domain.ReadModels;
using Estudaki.Modules.Analytics.Domain.Repositories;
using Estudaki.Modules.Analytics.Domain.Services;
using Microsoft.EntityFrameworkCore;

namespace Estudaki.Modules.Analytics.Infrastructure.Data.Repositories;

public sealed class AnalyticsRepository(AnalyticsDbContext db) : IAnalyticsRepository
{
    private static readonly TimeSpan SessionTimeout = TimeSpan.FromMinutes(30);
    private const string TimeZone = AnalyticsCalendar.TimeZoneId;

    public async Task<(Guid VisitorId, Guid SessionId)> CreateOrRetrieveVisitorSessionAsync(
        Guid visitorId,
        Guid? sessionId,
        CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        var activeSince = now - SessionTimeout;

        // O advisory lock serializa as requisições do mesmo visitante; Read Committed basta e evita
        // as falhas de serialização que o nível Serializable gerava sob carga.
        await using var transaction = await db.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.ReadCommitted, cancellationToken);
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

        session ??= await db.VisitorSessions
            .Where(item => item.VisitorId == visitor.Id &&
                           item.EndedAt == null &&
                           item.LastActivityAt >= activeSince)
            .OrderByDescending(item => item.LastActivityAt)
            .FirstOrDefaultAsync(cancellationToken);

        if (session is null || session.EndedAt is not null || session.LastActivityAt < activeSince)
        {
            if (session is not null)
                session.EndedAt ??= now;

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

    public async Task<bool> TouchSessionAsync(Guid sessionId, CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        var activeSince = now - SessionTimeout;
        var updated = await db.VisitorSessions
            .Where(session => session.Id == sessionId &&
                              session.EndedAt == null &&
                              session.LastActivityAt >= activeSince)
            .ExecuteUpdateAsync(setters => setters.SetProperty(session => session.LastActivityAt, now),
                cancellationToken);
        return updated > 0;
    }

    public async Task RegisterQuestionViewAsync(
        Guid? sessionId,
        string questionId,
        QuestionViewContext context,
        CancellationToken cancellationToken = default)
    {
        var view = new QuestionView
        {
            Id = Guid.NewGuid(),
            SessionId = sessionId,
            QuestionId = questionId,
            Context = context,
            CreatedAt = DateTime.UtcNow
        };
        db.QuestionViews.Add(view);

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException) when (sessionId is not null)
        {
            // Visualização repetida na mesma sessão: o índice único já a contou.
            db.Entry(view).State = EntityState.Detached;
            if (!await db.QuestionViews.AnyAsync(
                    item => item.SessionId == sessionId &&
                            item.QuestionId == questionId &&
                            item.Context == context,
                    cancellationToken))
                throw;
        }
    }

    public async Task RegisterQuestionAttemptAsync(
        Guid? sessionId,
        string questionId,
        string optionSelected,
        CancellationToken cancellationToken = default)
    {
        var attempt = new QuestionAttempt
        {
            Id = Guid.NewGuid(),
            SessionId = sessionId,
            QuestionId = questionId,
            OptionSelected = optionSelected,
            CreatedAt = DateTime.UtcNow
        };
        db.QuestionAttempts.Add(attempt);

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException) when (sessionId is not null)
        {
            // Só a primeira resposta da sessão a cada questão é contada.
            db.Entry(attempt).State = EntityState.Detached;
            if (!await db.QuestionAttempts.AnyAsync(
                    item => item.SessionId == sessionId && item.QuestionId == questionId,
                    cancellationToken))
                throw;
        }
    }

    public async Task<AnalyticsVisitsReadModel> GetVisitsAnalyticsAsync(
        AnalyticsRange range,
        CancellationToken cancellationToken = default)
    {
        var (start, end) = (range.StartUtc, range.EndUtc);
        var sessions = db.VisitorSessions.AsNoTracking()
            .Where(session => session.StartedAt >= start && session.StartedAt < end);

        var totalSessions = await sessions.CountAsync(cancellationToken);
        var uniqueVisitors = await sessions.Select(session => session.VisitorId).Distinct()
            .CountAsync(cancellationToken);

        var visitorsInPeriod = db.AnonymousVisitors.AsNoTracking()
            .Where(visitor => visitor.Sessions.Any(session => session.StartedAt >= start && session.StartedAt < end));
        var newVisitors = await visitorsInPeriod
            .CountAsync(visitor => visitor.CreatedAt >= start && visitor.CreatedAt < end, cancellationToken);
        // Recorrente: voltou no período (mais de uma sessão) ou já tinha vindo antes dele.
        // A mesma regra vale com ou sem data inicial.
        var returningVisitors = await visitorsInPeriod
            .CountAsync(visitor =>
                visitor.CreatedAt < start ||
                visitor.Sessions.Count(session => session.StartedAt >= start && session.StartedAt < end) > 1,
                cancellationToken);

        var sessionsByDay = await sessions
            .GroupBy(session => TimeZoneInfo.ConvertTimeBySystemTimeZoneId(session.StartedAt, TimeZone).Date)
            .Select(group => new { Date = group.Key, Count = group.Count() })
            .ToListAsync(cancellationToken);
        var visitorsByDay = await sessions
            .GroupBy(session => TimeZoneInfo.ConvertTimeBySystemTimeZoneId(session.StartedAt, TimeZone).Date)
            .Select(group => new
            {
                Date = group.Key,
                Count = group.Select(session => session.VisitorId).Distinct().Count()
            })
            .ToListAsync(cancellationToken);

        var averageViewsPerSession = totalSessions == 0
            ? 0
            : await sessions.AverageAsync(session => (double)session.QuestionViews.Count(view =>
                view.Context == QuestionViewContext.Direct), cancellationToken);

        // Uma linha (um inteiro) por visitante do período.
        var sessionCounts = await sessions
            .GroupBy(session => session.VisitorId)
            .Select(group => group.Count())
            .ToListAsync(cancellationToken);
        var sessionsPerVisitor = sessionCounts
            .GroupBy(count => count)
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
            averageViewsPerSession,
            visitorsByDay.OrderBy(item => item.Date).Select(item => Daily(item.Date, item.Count)).ToList(),
            sessionsByDay.OrderBy(item => item.Date).Select(item => Daily(item.Date, item.Count)).ToList(),
            sessionsPerVisitor);
    }

    public async Task<AnalyticsQuestionsReadModel> GetQuestionsAnalyticsAsync(
        AnalyticsRange range,
        CancellationToken cancellationToken = default)
    {
        var (start, end) = (range.StartUtc, range.EndUtc);
        var allViews = db.QuestionViews.AsNoTracking()
            .Where(view => view.CreatedAt >= start && view.CreatedAt < end);
        // Visualizações reais (página da questão). Na busca, cada questão listada é só uma impressão.
        var views = allViews.Where(view => view.Context == QuestionViewContext.Direct);
        var attempts = db.QuestionAttempts.AsNoTracking()
            .Where(attempt => attempt.CreatedAt >= start && attempt.CreatedAt < end);

        var totalViews = await views.CountAsync(cancellationToken);
        var searchImpressions = await allViews.CountAsync(
            view => view.Context == QuestionViewContext.Search, cancellationToken);
        var totalAttempts = await attempts.CountAsync(cancellationToken);
        var distinctViewedQuestions = await views.Select(view => view.QuestionId)
            .Distinct()
            .CountAsync(cancellationToken);
        var distinctAttemptedQuestions = await attempts.Select(attempt => attempt.QuestionId)
            .Distinct()
            .CountAsync(cancellationToken);

        // Taxa de interação: das questões abertas em uma sessão, quantas foram respondidas nela.
        // Eventos anônimos (sem sessão) ficam de fora.
        var viewedPairs = views
            .Where(view => view.SessionId != null)
            .Select(view => new { view.SessionId, view.QuestionId })
            .Distinct();
        var totalViewedPairs = await viewedPairs.CountAsync(cancellationToken);
        var matchedPairs = await viewedPairs
            .CountAsync(pair => attempts.Any(attempt =>
                attempt.SessionId == pair.SessionId && attempt.QuestionId == pair.QuestionId),
                cancellationToken);

        var viewsByDay = await views
            .GroupBy(view => TimeZoneInfo.ConvertTimeBySystemTimeZoneId(view.CreatedAt, TimeZone).Date)
            .Select(group => new { Date = group.Key, Count = group.Count() })
            .ToListAsync(cancellationToken);
        var attemptsByDay = await attempts
            .GroupBy(attempt => TimeZoneInfo.ConvertTimeBySystemTimeZoneId(attempt.CreatedAt, TimeZone).Date)
            .Select(group => new { Date = group.Key, Count = group.Count() })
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
            searchImpressions,
            totalAttempts,
            distinctViewedQuestions,
            distinctAttemptedQuestions,
            totalViewedPairs == 0 ? 0 : (double)matchedPairs / totalViewedPairs * 100,
            viewsByDay.OrderBy(item => item.Date).Select(item => Daily(item.Date, item.Count)).ToList(),
            attemptsByDay.OrderBy(item => item.Date).Select(item => Daily(item.Date, item.Count)).ToList(),
            answerBreakdowns,
            topViewed,
            topAttempted);
    }

    /// <summary>Dia local (Brasília), sem fuso, para não ser deslocado na serialização.</summary>
    private static AnalyticsDailyCount Daily(DateTime localDate, int count)
        => new(DateTime.SpecifyKind(localDate.Date, DateTimeKind.Unspecified), count);
}

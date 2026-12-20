using Estudaki.Modules.Analytics.Domain.Entities;
using Estudaki.Modules.Analytics.Domain.Enums;
using Estudaki.Modules.Analytics.Domain.Services;
using Estudaki.Modules.Analytics.Infrastructure.Data.Repositories;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Estudaki.Modules.Analytics.Tests.Postgres;

public sealed class AnalyticsRepositoryPostgresTests(PostgresDatabase database)
    : IClassFixture<PostgresDatabase>, IAsyncLifetime
{
    public Task InitializeAsync() => database.ResetAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    [PostgresFact]
    public async Task LongSessionStaysActiveWhileEventsArrive()
    {
        var visitorId = Guid.NewGuid();
        Guid sessionId;
        await using (var db = database.CreateContext())
            (_, sessionId) = await new AnalyticsRepository(db).CreateOrRetrieveVisitorSessionAsync(visitorId, null);

        // Um evento a cada 20 minutos, por uma hora: a sessão não expira.
        for (var step = 0; step < 3; step++)
        {
            await MoveLastActivityBackAsync(sessionId, TimeSpan.FromMinutes(20));
            await using var db = database.CreateContext();
            Assert.True(await new AnalyticsRepository(db).TouchSessionAsync(sessionId));
        }

        await using (var db = database.CreateContext())
        {
            var session = await db.VisitorSessions.SingleAsync();
            Assert.Equal(sessionId, session.Id);
            Assert.True(DateTime.UtcNow - session.LastActivityAt < TimeSpan.FromMinutes(1));
        }

        // Sem eventos por mais de 30 minutos, expira.
        await MoveLastActivityBackAsync(sessionId, TimeSpan.FromMinutes(31));
        await using (var db = database.CreateContext())
            Assert.False(await new AnalyticsRepository(db).TouchSessionAsync(sessionId));
    }

    [PostgresFact]
    public async Task ConcurrentSessionCreationForTheSameVisitorYieldsOneSession()
    {
        var visitorId = Guid.NewGuid();

        var results = await Task.WhenAll(Enumerable.Range(0, 20).Select(async _ =>
        {
            await using var db = database.CreateContext();
            return await new AnalyticsRepository(db).CreateOrRetrieveVisitorSessionAsync(visitorId, null);
        }));

        Assert.Single(results.Select(result => result.SessionId).Distinct());
        await using var check = database.CreateContext();
        Assert.Equal(1, await check.AnonymousVisitors.CountAsync());
        Assert.Equal(1, await check.VisitorSessions.CountAsync());
    }

    [PostgresFact]
    public async Task EventsAt10PmInBrasiliaCountOnThatDay()
    {
        // 09/12/2026 22:00 em Brasília = 10/12/2026 01:00 UTC.
        var evening = new DateTime(2026, 12, 10, 1, 0, 0, DateTimeKind.Utc);
        var sessionId = await SeedEventsAsync(evening);
        var day = new DateOnly(2026, 12, 9);
        Assert.True(AnalyticsCalendar.TryCreateRange(day, day, out var range));

        await using var db = database.CreateContext();
        var repository = new AnalyticsRepository(db);
        var questions = await repository.GetQuestionsAnalyticsAsync(range);
        var visits = await repository.GetVisitsAnalyticsAsync(range);

        var expected = new DateTime(2026, 12, 9);
        Assert.Equal((expected, 1), Single(questions.ViewsByDay));
        Assert.Equal((expected, 1), Single(questions.AttemptsByDay));
        Assert.Equal((expected, 1), Single(visits.SessionsByDay));
        Assert.Equal((expected, 1), Single(visits.VisitorsByDay));

        var nextDay = day.AddDays(1);
        Assert.True(AnalyticsCalendar.TryCreateRange(nextDay, nextDay, out var nextRange));
        Assert.Equal(0, (await repository.GetQuestionsAnalyticsAsync(nextRange)).TotalViews);
        Assert.NotEqual(Guid.Empty, sessionId);
    }

    [PostgresFact]
    public async Task RepeatedViewInTheSameSessionIsCountedOnce()
    {
        var sessionId = await SeedEventsAsync(DateTime.UtcNow);

        await using (var db = database.CreateContext())
            await new AnalyticsRepository(db).RegisterQuestionViewAsync(sessionId, "q1", QuestionViewContext.Direct);

        await using var check = database.CreateContext();
        Assert.Equal(1, await check.QuestionViews.CountAsync(view => view.Context == QuestionViewContext.Direct));
    }

    private static (DateTime Date, int Count) Single(IReadOnlyList<Domain.ReadModels.AnalyticsDailyCount> days)
    {
        var day = Assert.Single(days);
        return (day.Date, day.Count);
    }

    private async Task MoveLastActivityBackAsync(Guid sessionId, TimeSpan idle)
    {
        await using var db = database.CreateContext();
        var lastActivity = DateTime.UtcNow - idle;
        await db.VisitorSessions.Where(session => session.Id == sessionId)
            .ExecuteUpdateAsync(setters => setters.SetProperty(session => session.LastActivityAt, lastActivity));
    }

    /// <summary>Um visitante com uma sessão, uma visualização e uma tentativa no instante dado.</summary>
    private async Task<Guid> SeedEventsAsync(DateTime atUtc)
    {
        var visitor = new AnonymousVisitor { Id = Guid.NewGuid(), CreatedAt = atUtc, LastSeenAt = atUtc };
        var session = new VisitorSession
        {
            Id = Guid.NewGuid(), VisitorId = visitor.Id, StartedAt = atUtc, LastActivityAt = atUtc
        };
        await using var db = database.CreateContext();
        db.AnonymousVisitors.Add(visitor);
        db.VisitorSessions.Add(session);
        db.QuestionViews.Add(new QuestionView
        {
            Id = Guid.NewGuid(), SessionId = session.Id, QuestionId = "q1",
            Context = QuestionViewContext.Direct, CreatedAt = atUtc
        });
        db.QuestionAttempts.Add(new QuestionAttempt
        {
            Id = Guid.NewGuid(), SessionId = session.Id, QuestionId = "q1", OptionSelected = "A", CreatedAt = atUtc
        });
        await db.SaveChangesAsync();
        return session.Id;
    }
}

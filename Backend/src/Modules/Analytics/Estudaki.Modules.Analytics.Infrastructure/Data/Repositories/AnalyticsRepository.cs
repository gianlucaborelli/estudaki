using Estudaki.Modules.Analytics.Domain.Entities;
using Estudaki.Modules.Analytics.Domain.Enums;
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
}

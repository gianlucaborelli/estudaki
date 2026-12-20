using Estudaki.Modules.Questions.Domain.Entities;
using Estudaki.Modules.Questions.Domain.Repositories;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Estudaki.Modules.Questions.Infrastructure.Data.Repositories;

public class QuestionReviewRepository(QuestionsDbContext context) : IQuestionReviewRepository
{
    private const string UniqueViolation = "23505";

    private IQueryable<QuestionReviewRequest> Reviews
        => context.QuestionReviews.Include(review => review.Decisions).ThenInclude(decision => decision.Changes);

    public async Task<IReadOnlyList<QuestionReviewRequest>> AddPendingAsync(
        IReadOnlyList<QuestionReviewRequest> reviews,
        CancellationToken cancellationToken = default)
    {
        var inserted = new List<QuestionReviewRequest>(reviews.Count);
        foreach (var review in reviews)
        {
            context.QuestionReviews.Add(review);
            try
            {
                await context.SaveChangesAsync(cancellationToken);
                inserted.Add(review);
            }
            catch (DbUpdateException ex) when (IsUniqueViolation(ex))
            {
                // Another request opened a review for this question first.
                context.Entry(review).State = EntityState.Detached;
            }
        }

        return inserted;
    }

    public Task<QuestionReviewRequest?> GetAsync(Guid id, CancellationToken cancellationToken = default)
        => Reviews.FirstOrDefaultAsync(review => review.Id == id, cancellationToken);

    public async Task<IReadOnlyList<QuestionReviewRequest>> GetLatestByQuestionsAsync(
        IReadOnlyCollection<string> questionIds,
        CancellationToken cancellationToken = default)
    {
        if (questionIds.Count == 0)
            return [];

        var ids = questionIds.Distinct().ToList();
        // A question has few reviews: pick the latest of each one in memory.
        var keys = await context.QuestionReviews.AsNoTracking()
            .Where(review => ids.Contains(review.QuestionId))
            .Select(review => new { review.Id, review.QuestionId, review.RequestedAt })
            .ToListAsync(cancellationToken);
        var latestIds = keys
            .GroupBy(key => key.QuestionId)
            .Select(group => group.OrderByDescending(key => key.RequestedAt).ThenByDescending(key => key.Id).First().Id)
            .ToList();

        return await Reviews.AsNoTracking()
            .Where(review => latestIds.Contains(review.Id))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<QuestionReviewRequest>> GetHistoryAsync(string questionId,
        CancellationToken cancellationToken = default)
        => await Reviews.AsNoTracking()
            .Where(review => review.QuestionId == questionId)
            .OrderByDescending(review => review.RequestedAt)
            .ThenByDescending(review => review.Id)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<QuestionReviewRequest>> GetPendingRequestedBeforeAsync(DateTime requestedBefore,
        CancellationToken cancellationToken = default)
        => await context.QuestionReviews
            .Where(review => review.Status == QuestionReviewStatus.Pending && review.RequestedAt < requestedBefore)
            .OrderBy(review => review.RequestedAt)
            .ToListAsync(cancellationToken);

    public async Task UpdateAsync(QuestionReviewRequest review, CancellationToken cancellationToken = default)
    {
        Track(review);
        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            context.ChangeTracker.Clear();
            throw new QuestionReviewConcurrencyException(review.Id, ex);
        }
    }

    public async Task<DecisionSaveResult> SaveDecisionAsync(QuestionReviewRequest review,
        IReadOnlyCollection<QuestionReviewNote> notes, CancellationToken cancellationToken = default)
    {
        Track(review);
        // Same SaveChanges, so same transaction: the notes exist only if the decision was saved.
        context.QuestionReviewNotes.AddRange(notes);
        // Always touch the review row so two concurrent decisions on the same review conflict
        // (otherwise both could miss that they decided the last items).
        context.Entry(review).State = EntityState.Modified;
        try
        {
            await context.SaveChangesAsync(cancellationToken);
            return DecisionSaveResult.Saved;
        }
        catch (DbUpdateConcurrencyException)
        {
            context.ChangeTracker.Clear();
            return DecisionSaveResult.Conflict;
        }
        catch (DbUpdateException ex) when (IsUniqueViolation(ex))
        {
            context.ChangeTracker.Clear();
            return DecisionSaveResult.AlreadyDecided;
        }
    }

    private void Track(QuestionReviewRequest review)
    {
        if (context.Entry(review).State == EntityState.Detached)
            context.QuestionReviews.Attach(review);
    }

    private static bool IsUniqueViolation(DbUpdateException ex)
        => ex.InnerException is PostgresException { SqlState: UniqueViolation };
}

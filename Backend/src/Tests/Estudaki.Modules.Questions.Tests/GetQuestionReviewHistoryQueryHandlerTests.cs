using Estudaki.Modules.Questions.Application.Queries.Reviews.GetQuestionReviewHistory;
using Estudaki.Modules.Questions.Domain.Entities;
using Estudaki.Modules.Questions.Tests.Fakes;
using MongoDB.Bson;

namespace Estudaki.Modules.Questions.Tests;

public class GetQuestionReviewHistoryQueryHandlerTests
{
    private readonly ReviewTestContext _context = new();

    private GetQuestionReviewHistoryQueryHandler Handler() => new(_context.Questions, _context.Reviews);

    [Fact]
    public async Task Lists_the_reviews_most_recent_first_with_the_decision_counts()
    {
        var question = _context.AddQuestion(_context.AddPublicNotice());
        var now = DateTime.UtcNow;
        var old = _context.AddReview(question, review => review.PublishFailed(now), now.AddDays(-2));
        var decided = _context.AddReview(question, review =>
        {
            review.Complete(3, now);
            string[] fields = ["statement", "alternative:A", "subAreas"];
            review.Decide("statement", ReviewDecision.Accepted, "ana", fields, now);
            review.Decide("alternative:A", ReviewDecision.Accepted, "ana", fields, now);
            review.Decide("subAreas", ReviewDecision.Rejected, "bia", fields, now);
        }, now.AddDays(-1));
        var latest = _context.AddReview(question, requestedAt: now);
        _context.AddReview(_context.AddQuestion(_context.AddPublicNotice()));

        var history = await Handler().HandleAsync(new GetQuestionReviewHistoryQuery(question.Id));

        Assert.NotNull(history);
        Assert.Equal([latest.Id, decided.Id, old.Id], history.Select(entry => entry.ReviewId));
        var entry = history[1];
        Assert.Equal("Decided", entry.Status);
        Assert.Equal(2, entry.AcceptedCount);
        Assert.Equal(1, entry.RejectedCount);
        Assert.Equal("publish_failed", history[2].Error);
    }

    [Fact]
    public async Task Unknown_question_returns_null_and_never_reviewed_returns_empty()
    {
        Assert.Null(await Handler().HandleAsync(new GetQuestionReviewHistoryQuery(ObjectId.GenerateNewId().ToString())));

        var question = _context.AddQuestion(_context.AddPublicNotice());
        Assert.Empty((await Handler().HandleAsync(new GetQuestionReviewHistoryQuery(question.Id)))!);
    }
}

using Estudaki.Modules.Questions.Application.Commands.Reviews.ExpirePendingQuestionReviews;
using Estudaki.Modules.Questions.Application.Reviews;
using Estudaki.Modules.Questions.Domain.Entities;
using Estudaki.Modules.Questions.Tests.Fakes;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Estudaki.Modules.Questions.Tests;

public class ExpirePendingQuestionReviewsCommandHandlerTests
{
    private readonly ReviewTestContext _context = new();

    private ExpirePendingQuestionReviewsCommandHandler Handler(int timeoutMinutes = 30) => new(
        _context.Reviews, _context.Progress, Options.Create(new QuestionReviewOptions { PendingTimeoutMinutes = timeoutMinutes }),
        NullLogger<ExpirePendingQuestionReviewsCommandHandler>.Instance);

    [Fact]
    public async Task Only_overdue_pending_reviews_expire_with_one_notification_each()
    {
        var notice = _context.AddPublicNotice();
        var now = DateTime.UtcNow;
        var overdue = _context.AddReview(_context.AddQuestion(notice), requestedAt: now.AddMinutes(-31));
        var overdueToo = _context.AddReview(_context.AddQuestion(notice), requestedAt: now.AddHours(-2));
        var recent = _context.AddReview(_context.AddQuestion(notice), requestedAt: now.AddMinutes(-5));
        var awaiting = _context.AddReview(_context.AddQuestion(notice), review => review.Complete(1, now), now.AddHours(-3));

        var expired = await Handler().HandleAsync(new ExpirePendingQuestionReviewsCommand());

        Assert.Equal(2, expired);
        Assert.All([overdue, overdueToo], review =>
        {
            Assert.Equal(QuestionReviewStatus.Failed, review.Status);
            Assert.Equal("timeout", review.Error);
        });
        Assert.Equal(QuestionReviewStatus.Pending, recent.Status);
        Assert.Equal(QuestionReviewStatus.AwaitingDecision, awaiting.Status);
        Assert.Equal(2, _context.Notifier.Updates.Count);
        Assert.All(_context.Notifier.Updates, update => Assert.Equal("timeout", update.Error));
    }

    [Fact]
    public async Task The_deadline_comes_from_the_configuration()
    {
        var notice = _context.AddPublicNotice();
        var review = _context.AddReview(_context.AddQuestion(notice), requestedAt: DateTime.UtcNow.AddMinutes(-2));

        Assert.Equal(0, await Handler(timeoutMinutes: 30).HandleAsync(new ExpirePendingQuestionReviewsCommand()));
        Assert.Equal(1, await Handler(timeoutMinutes: 1).HandleAsync(new ExpirePendingQuestionReviewsCommand()));
        Assert.Equal(QuestionReviewStatus.Failed, review.Status);
    }
}

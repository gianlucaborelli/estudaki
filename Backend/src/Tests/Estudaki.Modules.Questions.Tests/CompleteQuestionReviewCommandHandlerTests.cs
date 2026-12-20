using Estudaki.Commons.Core.AI.Consultations;
using Estudaki.Commons.Core.AI.Consultations.QuestionReview;
using Estudaki.Modules.Questions.Application.Commands.Reviews.CompleteQuestionReview;
using Estudaki.Modules.Questions.Application.Reviews;
using Estudaki.Modules.Questions.Domain.Entities;
using Estudaki.Modules.Questions.Tests.Fakes;
using Microsoft.Extensions.Logging.Abstractions;

namespace Estudaki.Modules.Questions.Tests;

public class CompleteQuestionReviewCommandHandlerTests
{
    private readonly ReviewTestContext _context = new();

    private CompleteQuestionReviewCommandHandler Handler() => new(
        _context.Reviews, _context.Records, _context.Progress, NullLogger<CompleteQuestionReviewCommandHandler>.Instance);

    private (Question Question, QuestionReviewRequest Review) PendingReview()
    {
        var notice = _context.AddPublicNotice();
        var question = _context.AddQuestion(notice);
        _context.AddQuestion(notice);
        return (question, _context.AddReview(question));
    }

    private void StoreRecord(Question question, QuestionReviewRequest review, Action<ReviewQuestionInput> correct)
    {
        var input = ReviewQuestionInputMapper.Map(question, []);
        var corrected = ReviewQuestionInputMapper.Map(question, []);
        correct(corrected);
        _context.Storage.PutRecord(new AiConsultationRecord<ReviewQuestionInput, QuestionReview>
        {
            ConsultationId = review.Id,
            Type = AiConsultationType.QuestionReview,
            Input = input,
            Output = new QuestionReview { Question = corrected, HasDefects = true, Summary = "OCR" }
        });
    }

    private static CompleteQuestionReviewCommand Completed(QuestionReviewRequest review,
        AiConsultationOutcome outcome = AiConsultationOutcome.Completed, string? error = null,
        AiConsultationType type = AiConsultationType.QuestionReview)
        => new(review.Id, type, outcome, error);

    [Fact]
    public async Task With_changes_the_review_awaits_a_decision_and_is_notified()
    {
        var (question, review) = PendingReview();
        StoreRecord(question, review, corrected => corrected.Statement.Text = "<p>Enunciado corrigido</p>");

        await Handler().HandleAsync(Completed(review));

        Assert.Equal(QuestionReviewStatus.AwaitingDecision, review.Status);
        var update = Assert.Single(_context.Notifier.Updates);
        Assert.Equal(review.Id, update.ReviewId);
        Assert.Equal(question.Id, update.QuestionId);
        Assert.Equal("AwaitingDecision", update.Status);
        Assert.Equal(new QuestionReviewCounts(0, 0, 1, 0, 1), update.Counts);
    }

    [Fact]
    public async Task Without_changes_the_review_is_decided()
    {
        var (question, review) = PendingReview();
        StoreRecord(question, review, corrected => corrected.Alternatives[0].IsCorrect = false);

        await Handler().HandleAsync(Completed(review));

        Assert.Equal(QuestionReviewStatus.Decided, review.Status);
        Assert.Equal("Decided", Assert.Single(_context.Notifier.Updates).Status);
    }

    [Fact]
    public async Task A_failed_consultation_fails_the_review_with_its_code()
    {
        var (_, review) = PendingReview();

        await Handler().HandleAsync(Completed(review, AiConsultationOutcome.Failed, "prompt_not_found"));

        Assert.Equal(QuestionReviewStatus.Failed, review.Status);
        Assert.Equal("prompt_not_found", review.Error);
        Assert.Equal("prompt_not_found", Assert.Single(_context.Notifier.Updates).Error);
    }

    [Fact]
    public async Task Repeated_notices_and_reviews_expired_by_timeout_are_ignored()
    {
        var (question, review) = PendingReview();
        StoreRecord(question, review, corrected => corrected.Statement.Text = "x");
        await Handler().HandleAsync(Completed(review));
        await Handler().HandleAsync(Completed(review));

        var (_, expired) = PendingReview();
        expired.Expire(DateTime.UtcNow);
        await Handler().HandleAsync(Completed(expired));

        Assert.Equal(QuestionReviewStatus.AwaitingDecision, review.Status);
        Assert.Equal(QuestionReviewStatus.Failed, expired.Status);
        Assert.Equal("timeout", expired.Error);
        Assert.Single(_context.Notifier.Updates);
        Assert.Equal(1, _context.Reviews.Updates);
    }

    [Fact]
    public async Task Other_consultation_types_and_unknown_reviews_are_ignored()
    {
        var (_, review) = PendingReview();

        await Handler().HandleAsync(Completed(review, type: (AiConsultationType)99));
        await Handler().HandleAsync(new CompleteQuestionReviewCommand(Guid.NewGuid(), AiConsultationType.QuestionReview,
            AiConsultationOutcome.Completed, null));

        Assert.Equal(QuestionReviewStatus.Pending, review.Status);
        Assert.Empty(_context.Notifier.Updates);
    }

    [Fact]
    public async Task An_unreadable_record_throws_and_keeps_the_review_pending()
    {
        var (_, review) = PendingReview();
        _context.Storage.FailReads = true;

        await Assert.ThrowsAsync<InvalidOperationException>(() => Handler().HandleAsync(Completed(review)));

        Assert.Equal(QuestionReviewStatus.Pending, review.Status);
        Assert.Empty(_context.Notifier.Updates);
    }
}

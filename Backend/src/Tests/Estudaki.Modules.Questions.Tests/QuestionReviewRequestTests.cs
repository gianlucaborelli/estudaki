using Estudaki.Modules.Questions.Domain.Entities;
using Estudaki.Modules.Questions.Tests.Fakes;

namespace Estudaki.Modules.Questions.Tests;

public class QuestionReviewRequestTests
{
    private static readonly DateTime Now = new(2026, 12, 19, 12, 0, 0, DateTimeKind.Utc);

    private static QuestionReviewRequest Pending() => QuestionReviewRequest.Create("q1", "n1", "user", Now);

    [Fact]
    public void Create_is_pending_and_in_progress()
    {
        var review = Pending();

        Assert.Equal(QuestionReviewStatus.Pending, review.Status);
        Assert.True(review.IsInProgress);
        Assert.NotEqual(Guid.Empty, review.Id);
    }

    [Fact]
    public void PublishFailed_and_Expire_fail_a_pending_review()
    {
        var unpublished = Pending();
        var expired = Pending();

        Assert.True(unpublished.PublishFailed(Now));
        Assert.True(expired.Expire(Now));

        Assert.Equal(QuestionReviewStatus.Failed, unpublished.Status);
        Assert.Equal("publish_failed", unpublished.Error);
        Assert.Equal("timeout", expired.Error);
        Assert.False(expired.IsInProgress);
    }

    [Fact]
    public void Complete_with_items_awaits_a_decision()
    {
        var review = Pending();

        Assert.True(review.Complete(3, Now));

        Assert.Equal(QuestionReviewStatus.AwaitingDecision, review.Status);
        Assert.Equal(Now, review.CompletedAt);
        Assert.True(review.IsInProgress);
    }

    [Fact]
    public void Complete_without_items_is_decided()
    {
        var review = Pending();

        review.Complete(0, Now);

        Assert.Equal(QuestionReviewStatus.Decided, review.Status);
        Assert.Equal(Now, review.DecidedAt);
    }

    [Fact]
    public void CompleteFailed_keeps_the_ai_code()
    {
        var review = Pending();

        review.CompleteFailed("invalid_response", Now);

        Assert.Equal(QuestionReviewStatus.Failed, review.Status);
        Assert.Equal("invalid_response", review.Error);
    }

    [Fact]
    public void Notices_on_a_review_that_is_not_pending_change_nothing()
    {
        var expired = Pending();
        expired.Expire(Now);
        var awaiting = Pending();
        awaiting.Complete(1, Now);

        Assert.False(expired.Complete(2, Now.AddMinutes(1)));
        Assert.False(expired.CompleteFailed("provider_error", Now));
        Assert.False(awaiting.Complete(0, Now));
        Assert.False(awaiting.Expire(Now));

        Assert.Equal(QuestionReviewStatus.Failed, expired.Status);
        Assert.Equal("timeout", expired.Error);
        Assert.Equal(QuestionReviewStatus.AwaitingDecision, awaiting.Status);
    }

    [Fact]
    public void Deciding_the_last_item_decides_the_review()
    {
        var review = Pending();
        review.Complete(2, Now);
        string[] fields = ["statement", "mainArea"];

        review.Decide("statement", ReviewDecision.Accepted, "user", fields, Now);
        Assert.Equal(QuestionReviewStatus.AwaitingDecision, review.Status);

        review.Decide("mainArea", ReviewDecision.Rejected, "other", fields, Now.AddMinutes(1));
        Assert.Equal(QuestionReviewStatus.Decided, review.Status);
        Assert.Equal(Now.AddMinutes(1), review.DecidedAt);
        Assert.Equal(2, review.Decisions.Count);
    }

    [Fact]
    public void The_item_outcome_comes_from_its_changes()
    {
        QuestionReviewChangeDecision Change(string id, ReviewDecision decision) => new(id, decision, "a", "b");

        Assert.Equal(ReviewDecision.Accepted, QuestionReviewDecision.Outcome([Change("1", ReviewDecision.Accepted), Change("2", ReviewDecision.Accepted)]));
        Assert.Equal(ReviewDecision.Rejected, QuestionReviewDecision.Outcome([Change("1", ReviewDecision.Rejected)]));
        Assert.Equal(ReviewDecision.PartiallyAccepted, QuestionReviewDecision.Outcome([Change("1", ReviewDecision.Accepted), Change("2", ReviewDecision.Rejected)]));
        Assert.Throws<ArgumentException>(() => QuestionReviewDecision.Outcome([]));
        Assert.Throws<ArgumentException>(() => Change("1", ReviewDecision.PartiallyAccepted));
    }

    [Fact]
    public void A_note_needs_a_text_of_up_to_500_characters()
    {
        QuestionReviewNote Note(string text) => QuestionReviewNote.Create(ReviewNoteTarget.Question, "q1", "statement",
            "o ", "", "com os ", "países", text, Guid.NewGuid(), "ana", Now);

        Assert.Equal("Está no caderno.", Note("  Está no caderno. ").Note);
        Assert.Throws<ArgumentException>(() => Note("   "));
        Assert.Throws<ArgumentException>(() => Note(new string('x', 501)));
    }

    [Fact]
    public void Decide_rejects_unknown_repeated_items_and_wrong_states()
    {
        var review = Pending();
        string[] fields = ["statement", "mainArea"];
        Assert.Throws<InvalidOperationException>(() => review.Decide("statement", ReviewDecision.Accepted, "u", fields, Now));

        review.Complete(2, Now);
        review.Decide("statement", ReviewDecision.Accepted, "u", fields, Now);

        Assert.Throws<InvalidOperationException>(() => review.Decide("statement", ReviewDecision.Rejected, "u", fields, Now));
        Assert.Throws<ArgumentException>(() => review.Decide("subAreas", ReviewDecision.Rejected, "u", fields, Now));
    }
}

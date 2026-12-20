using Estudaki.Modules.Questions.Application.Queries.Reviews.GetPublicNoticeReviewProgress;
using Estudaki.Modules.Questions.Application.Reviews;
using Estudaki.Modules.Questions.Tests.Fakes;
using MongoDB.Bson;

namespace Estudaki.Modules.Questions.Tests;

public class GetPublicNoticeReviewProgressQueryHandlerTests
{
    private readonly ReviewTestContext _context = new();

    private GetPublicNoticeReviewProgressQueryHandler Handler() => new(_context.PublicNotices, _context.Progress);

    [Fact]
    public async Task Counts_the_latest_review_of_each_question()
    {
        var notice = _context.AddPublicNotice();
        var now = DateTime.UtcNow;
        var retried = _context.AddQuestion(notice);
        _context.AddReview(retried, review => review.PublishFailed(now), now.AddMinutes(-10));
        var latest = _context.AddReview(retried, requestedAt: now);
        var awaiting = _context.AddQuestion(notice);
        _context.AddReview(awaiting, review => review.Complete(2, now));
        var decided = _context.AddQuestion(notice);
        _context.AddReview(decided, review => review.Complete(0, now));
        var failed = _context.AddQuestion(notice);
        _context.AddReview(failed, review => review.Expire(now));
        var never = _context.AddQuestion(notice);

        var progress = await Handler().HandleAsync(new GetPublicNoticeReviewProgressQuery(notice.Id));

        Assert.NotNull(progress);
        Assert.Equal(new QuestionReviewCounts(1, 1, 1, 1, 1), progress.Counts);
        var retriedItem = progress.Questions.Single(item => item.QuestionId == retried.Id);
        Assert.Equal(latest.Id, retriedItem.LatestReviewId);
        Assert.Equal("Pending", retriedItem.Status);
        var neverItem = progress.Questions.Single(item => item.QuestionId == never.Id);
        Assert.Equal("None", neverItem.Status);
        Assert.Null(neverItem.LatestReviewId);
        Assert.Equal("timeout", progress.Questions.Single(item => item.QuestionId == failed.Id).Error);
    }

    [Fact]
    public async Task Returns_the_number_of_each_question_in_the_public_notice()
    {
        var notice = _context.AddPublicNotice();
        var numbered = _context.AddQuestion(notice, question => question.Exams[0].QuestionNumber = 37);
        var unnumbered = _context.AddQuestion(notice, question => question.Exams[0].QuestionNumber = 0);

        var progress = await Handler().HandleAsync(new GetPublicNoticeReviewProgressQuery(notice.Id));

        Assert.NotNull(progress);
        Assert.Equal(37, progress.Questions.Single(item => item.QuestionId == numbered.Id).QuestionNumber);
        Assert.Null(progress.Questions.Single(item => item.QuestionId == unnumbered.Id).QuestionNumber);
    }

    [Fact]
    public async Task Unknown_public_notice_returns_null()
    {
        Assert.Null(await Handler().HandleAsync(new GetPublicNoticeReviewProgressQuery(ObjectId.GenerateNewId().ToString())));
        Assert.Null(await Handler().HandleAsync(new GetPublicNoticeReviewProgressQuery("bad")));
    }
}

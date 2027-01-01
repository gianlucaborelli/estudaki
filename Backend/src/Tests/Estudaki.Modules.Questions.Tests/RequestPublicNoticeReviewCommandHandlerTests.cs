using System.Text.Json;
using Estudaki.Commons.Core.AI.Consultations.QuestionReview;
using Estudaki.Modules.Questions.Application.Commands.Reviews.RequestPublicNoticeReview;
using Estudaki.Modules.Questions.Domain.Entities;
using Estudaki.Modules.Questions.Tests.Fakes;
using FluentValidation;
using Microsoft.Extensions.Logging.Abstractions;
using MongoDB.Bson;

namespace Estudaki.Modules.Questions.Tests;

public class RequestPublicNoticeReviewCommandHandlerTests
{
    private readonly ReviewTestContext _context = new();

    private RequestPublicNoticeReviewCommandHandler Handler() => new(
        new RequestPublicNoticeReviewCommandValidator(), _context.PublicNotices, _context.Questions, _context.Supports, _context.Notes,
        _context.Reviews, _context.Requester, _context.Progress, NullLogger<RequestPublicNoticeReviewCommandHandler>.Instance);

    private Task<RequestPublicNoticeReviewResult> Request(PublicNotice notice, bool dryRun = false)
        => Handler().HandleAsync(new RequestPublicNoticeReviewCommand(notice.Id, "user-1", dryRun));

    [Fact]
    public async Task Each_question_receives_only_its_own_notes()
    {
        var notice = _context.AddPublicNotice();
        var first = _context.AddQuestion(notice);
        var second = _context.AddQuestion(notice);
        _context.AddNote(ReviewNoteTarget.Question, first.Id, "statement", "Nota da primeira.");

        await Request(notice);

        var inputs = _context.Requester.Requests
            .Select(request => JsonSerializer.Deserialize<ReviewQuestionInput>(request.Input, new JsonSerializerOptions(JsonSerializerDefaults.Web))!)
            .ToDictionary(input => input.Id);
        Assert.Equal("Nota da primeira.", Assert.Single(inputs[first.Id].ReviewNotes).Note);
        Assert.Empty(inputs[second.Id].ReviewNotes);
    }

    [Fact]
    public async Task Sends_one_pending_review_per_question()
    {
        var notice = _context.AddPublicNotice();
        var support = new QuestionSupport { Id = ObjectId.GenerateNewId().ToString(), PublicNoticeId = notice.Id, Content = "<p>Apoio <img src=\"x.png\"></p>" };
        _context.Supports.Add(support);
        var first = _context.AddQuestion(notice, question => question.QuestionSupports = [support.Id]);
        _context.AddQuestion(notice);

        var result = await Request(notice);

        Assert.Equal(new RequestPublicNoticeReviewResult(true, 2, 2, 0, 0), result);
        Assert.Equal(2, _context.Reviews.Items.Count);
        Assert.All(_context.Reviews.Items, review => Assert.Equal(QuestionReviewStatus.Pending, review.Status));
        Assert.Equal(2, _context.Requester.Requests.Count);

        var request = _context.Requester.Requests.Single(item =>
            item.ConsultationId == _context.Reviews.Items.Single(review => review.QuestionId == first.Id).Id);
        Assert.Equal($"publicNotice:{notice.Id}", request.Reference);
        Assert.Equal("user-1", request.RequestedBy);
        var input = JsonSerializer.Deserialize<ReviewQuestionInput>(request.Input, new JsonSerializerOptions(JsonSerializerDefaults.Web))!;
        Assert.Equal(first.Id, input.Id);
        Assert.Equal($"support:{support.Id}", Assert.Single(input.QuestionSupports).Id);
        Assert.Equal("<p>Apoio [imagem]</p>", input.QuestionSupports[0].Text);
        Assert.DoesNotContain("x.png", request.Input);
        Assert.Equal(["alternative:A", "alternative:B"], input.Alternatives.Select(alternative => alternative.Id));
    }

    [Fact]
    public async Task Questions_with_a_review_in_progress_are_skipped()
    {
        var notice = _context.AddPublicNotice();
        var pending = _context.AddQuestion(notice);
        var awaiting = _context.AddQuestion(notice);
        var decided = _context.AddQuestion(notice);
        var failed = _context.AddQuestion(notice);
        _context.AddReview(pending);
        _context.AddReview(awaiting, review => review.Complete(1, DateTime.UtcNow));
        _context.AddReview(decided, review => review.Complete(0, DateTime.UtcNow));
        _context.AddReview(failed, review => review.PublishFailed(DateTime.UtcNow));

        var result = await Request(notice);

        Assert.Equal(new RequestPublicNoticeReviewResult(true, 4, 2, 2, 0), result);
        Assert.Equal([decided.Id, failed.Id], _context.Requester.Requests
            .Select(request => _context.Reviews.Items.Single(review => review.Id == request.ConsultationId).QuestionId)
            .Order());
    }

    [Fact]
    public async Task A_conflict_on_the_unique_index_counts_as_skipped()
    {
        var notice = _context.AddPublicNotice();
        var raced = _context.AddQuestion(notice);
        _context.AddQuestion(notice);
        _context.Reviews.ConflictOnInsert.Add(raced.Id);

        var result = await Request(notice);

        Assert.Equal(new RequestPublicNoticeReviewResult(true, 2, 1, 1, 0), result);
        Assert.Single(_context.Requester.Requests);
    }

    [Fact]
    public async Task A_publication_failure_fails_only_that_review()
    {
        var notice = _context.AddPublicNotice();
        _context.AddQuestion(notice);
        _context.AddQuestion(notice);
        _context.AddQuestion(notice);
        _context.Requester.FailOnCalls.Add(2);

        var result = await Request(notice);

        Assert.Equal(new RequestPublicNoticeReviewResult(true, 3, 2, 0, 1), result);
        var failed = Assert.Single(_context.Reviews.Items, review => review.Status == QuestionReviewStatus.Failed);
        Assert.Equal("publish_failed", failed.Error);
        Assert.Equal(2, _context.Reviews.Items.Count(review => review.Status == QuestionReviewStatus.Pending));
        var update = Assert.Single(_context.Notifier.Updates);
        Assert.Equal(failed.Id, update.ReviewId);
        Assert.Equal(1, update.Counts.Failed);
        Assert.Equal(2, update.Counts.Pending);
    }

    [Fact]
    public async Task Empty_public_notice_returns_zeros()
    {
        var notice = _context.AddPublicNotice();

        Assert.Equal(new RequestPublicNoticeReviewResult(true, 0, 0, 0, 0), await Request(notice));
        Assert.Empty(_context.Reviews.Items);
    }

    [Fact]
    public async Task Dry_run_only_counts()
    {
        var notice = _context.AddPublicNotice();
        var pending = _context.AddQuestion(notice);
        _context.AddQuestion(notice);
        _context.AddReview(pending);

        var result = await Request(notice, dryRun: true);

        Assert.Equal(new RequestPublicNoticeReviewResult(true, 2, 1, 1, 0), result);
        Assert.Single(_context.Reviews.Items);
        Assert.Empty(_context.Requester.Requests);
    }

    [Fact]
    public async Task Unknown_public_notice_is_not_found_and_invalid_id_is_rejected()
    {
        var result = await Handler().HandleAsync(
            new RequestPublicNoticeReviewCommand(ObjectId.GenerateNewId().ToString(), "user-1", false));
        Assert.False(result.Found);

        await Assert.ThrowsAsync<ValidationException>(() =>
            Handler().HandleAsync(new RequestPublicNoticeReviewCommand("not-an-id", "user-1", false)));
    }

    [Fact]
    public async Task Every_request_has_the_category_of_the_public_notice()
    {
        var notice = _context.AddPublicNotice();
        notice.ExamCategory = "BarExam";
        _context.AddQuestion(notice);
        _context.AddQuestion(notice);

        await Request(notice);

        Assert.Equal(["BarExam", "BarExam"], _context.Requester.Requests.Select(request => request.Category));
    }
}

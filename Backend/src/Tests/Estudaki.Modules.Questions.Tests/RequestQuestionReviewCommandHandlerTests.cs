using Estudaki.Modules.Questions.Application.Commands.Reviews.RequestQuestionReview;
using Estudaki.Modules.Questions.Domain.Entities;
using Estudaki.Modules.Questions.Domain.ValueObjects;
using Estudaki.Modules.Questions.Tests.Fakes;
using Microsoft.Extensions.Logging.Abstractions;
using MongoDB.Bson;

namespace Estudaki.Modules.Questions.Tests;

public class RequestQuestionReviewCommandHandlerTests
{
    private readonly ReviewTestContext _context = new();

    private RequestQuestionReviewCommandHandler Handler() => new(
        new RequestQuestionReviewCommandValidator(), _context.PublicNotices, _context.Questions, _context.Supports, _context.Notes, _context.Reviews,
        _context.Requester, _context.Progress, NullLogger<RequestQuestionReviewCommandHandler>.Instance);

    private Task<RequestQuestionReviewResult> Request(Question question)
        => Handler().HandleAsync(new RequestQuestionReviewCommand(question.Id, "user-1"));

    [Fact]
    public async Task Creates_a_pending_review_and_publishes_it()
    {
        var notice = _context.AddPublicNotice();
        var question = _context.AddQuestion(notice);

        var result = await Request(question);

        Assert.Null(result.Error);
        Assert.Equal("Pending", result.Status);
        var review = Assert.Single(_context.Reviews.Items);
        Assert.Equal(result.ReviewId, review.Id);
        Assert.Equal(notice.Id, review.PublicNoticeId);
        var request = Assert.Single(_context.Requester.Requests);
        Assert.Equal(review.Id, request.ConsultationId);
        Assert.Equal($"publicNotice:{notice.Id}", request.Reference);
    }

    [Fact]
    public async Task The_notes_of_the_question_and_of_its_support_texts_go_to_the_AI()
    {
        var notice = _context.AddPublicNotice();
        var support = new QuestionSupport { Id = ObjectId.GenerateNewId().ToString(), PublicNoticeId = notice.Id, Content = "<p>Base</p>" };
        _context.Supports.Add(support);
        var question = _context.AddQuestion(notice, q => q.QuestionSupports = [support.Id]);
        var other = _context.AddQuestion(notice);
        _context.AddNote(ReviewNoteTarget.Question, question.Id, "alternative:B", "Está assim no caderno.");
        _context.AddNote(ReviewNoteTarget.QuestionSupport, support.Id, $"support:{support.Id}", "Texto original.");
        _context.AddNote(ReviewNoteTarget.Question, other.Id, "statement", "De outra questão.");

        await Request(question);

        var input = System.Text.Json.JsonSerializer.Deserialize<Estudaki.Commons.Core.AI.Consultations.QuestionReview.ReviewQuestionInput>(
            Assert.Single(_context.Requester.Requests).Input, new System.Text.Json.JsonSerializerOptions(System.Text.Json.JsonSerializerDefaults.Web))!;
        Assert.Equal(["Está assim no caderno.", "Texto original."], input.ReviewNotes.Select(note => note.Note).Order());
        var note = input.ReviewNotes.Single(candidate => candidate.Field == "alternative:B");
        Assert.Equal("o ", note.Removed);
        Assert.Equal("com os ", note.ContextBefore);
    }

    [Fact]
    public async Task A_review_in_progress_blocks_a_new_one()
    {
        var question = _context.AddQuestion(_context.AddPublicNotice());
        _context.AddReview(question, review => review.Complete(2, DateTime.UtcNow));

        Assert.Equal(RequestQuestionReviewError.AlreadyInProgress, (await Request(question)).Error);
        Assert.Empty(_context.Requester.Requests);

        var raced = _context.AddQuestion(_context.AddPublicNotice());
        _context.Reviews.ConflictOnInsert.Add(raced.Id);
        Assert.Equal(RequestQuestionReviewError.AlreadyInProgress, (await Request(raced)).Error);
    }

    [Fact]
    public async Task Failed_or_decided_reviews_allow_a_new_one()
    {
        var failed = _context.AddQuestion(_context.AddPublicNotice());
        _context.AddReview(failed, review => review.Expire(DateTime.UtcNow), DateTime.UtcNow.AddMinutes(-1));
        var decided = _context.AddQuestion(_context.AddPublicNotice());
        _context.AddReview(decided, review => review.Complete(0, DateTime.UtcNow), DateTime.UtcNow.AddMinutes(-1));

        Assert.Equal("Pending", (await Request(failed)).Status);
        Assert.Equal("Pending", (await Request(decided)).Status);
    }

    [Fact]
    public async Task A_publication_failure_answers_failed()
    {
        var question = _context.AddQuestion(_context.AddPublicNotice());
        _context.Requester.FailAll = true;

        var result = await Request(question);

        Assert.Equal("Failed", result.Status);
        Assert.Equal("publish_failed", Assert.Single(_context.Reviews.Items).Error);
        Assert.Equal("Failed", Assert.Single(_context.Notifier.Updates).Status);
    }

    [Fact]
    public async Task Unknown_question_is_not_found()
    {
        var result = await Handler().HandleAsync(new RequestQuestionReviewCommand(ObjectId.GenerateNewId().ToString(), "user-1"));

        Assert.Equal(RequestQuestionReviewError.QuestionNotFound, result.Error);
    }

    // ---- Exam category (#49) ----

    [Fact]
    public async Task The_category_of_the_public_notice_goes_to_the_AI()
    {
        var notice = _context.AddPublicNotice();
        notice.ExamCategory = ExamCategories.BarExam;
        var question = _context.AddQuestion(notice, q => q.Exams.Add(new QuestionExam { PublicNoticeId = notice.Id, ExamId = "other-booklet" }));

        await Request(question);

        Assert.Equal("BarExam", Assert.Single(_context.Requester.Requests).Category);
    }

    [Fact]
    public async Task Without_the_public_notice_the_review_is_requested_without_a_category()
    {
        var notice = _context.AddPublicNotice();
        var question = _context.AddQuestion(notice);
        _context.PublicNotices.Items.Clear();

        var result = await Request(question);

        Assert.Equal("Pending", result.Status);
        Assert.Null(Assert.Single(_context.Requester.Requests).Category);
    }
}

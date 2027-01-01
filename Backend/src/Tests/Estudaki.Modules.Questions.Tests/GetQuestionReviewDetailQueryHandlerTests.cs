using Estudaki.Modules.Questions.Application.Queries.Reviews.GetQuestionReviewDetail;
using Estudaki.Modules.Questions.Application.Reviews;
using Estudaki.Modules.Questions.Domain.Entities;
using Estudaki.Modules.Questions.Domain.Reviews;
using Estudaki.Modules.Questions.Tests.Fakes;
using MongoDB.Bson;

namespace Estudaki.Modules.Questions.Tests;

public class GetQuestionReviewDetailQueryHandlerTests
{
    private readonly ReviewTestContext _context = new();

    private GetQuestionReviewDetailQueryHandler Handler() => new(_context.Reviews, _context.Details());

    private Task<QuestionReviewDetailResult> Get(QuestionReviewRequest review)
        => Handler().HandleAsync(new GetQuestionReviewDetailQuery(review.Id));

    private (Question Question, QuestionSupport Support) QuestionWithSharedSupport()
    {
        var notice = _context.AddPublicNotice();
        var support = new QuestionSupport { Id = ObjectId.GenerateNewId().ToString(), PublicNoticeId = notice.Id, Content = "<p>Texto base</p>" };
        _context.Supports.Add(support);
        var question = _context.AddQuestion(notice, q => q.QuestionSupports = [support.Id]);
        _context.AddQuestion(notice, q => q.QuestionSupports = [support.Id]);
        _context.AddQuestion(notice, q => q.QuestionSupports = [support.Id]);
        return (question, support);
    }

    [Fact]
    public async Task Lists_the_compared_items_with_summary_defects_and_support_usage()
    {
        var (question, support) = QuestionWithSharedSupport();
        var review = _context.AwaitingReview(question, corrected =>
        {
            corrected.Statement.Text = "<p>Enunciado</p>";
            corrected.QuestionSupports[0].Text = "<p>Texto base.</p>";
            corrected.SubAreas = ["Penas"];
        });

        var result = await Get(review);

        Assert.Null(result.Error);
        var detail = result.Detail!;
        Assert.Equal("AwaitingDecision", detail.Status);
        Assert.Equal("Erros de OCR", detail.Summary);
        Assert.Single(detail.Defects);
        Assert.Equal(["statement", $"support:{support.Id}", "subAreas"], detail.Items.Select(item => item.Field));
        Assert.All(detail.Items, item => Assert.Equal(QuestionReviewItemState.Pending, item.State));
        Assert.Equal(3, detail.Items.Single(item => item.Kind == QuestionReviewItemKind.Support).SupportUsageCount);
        Assert.Equal(new[] { "Penas" }, detail.Items.Single(item => item.Kind == QuestionReviewItemKind.SubAreas).AfterList);
    }

    [Fact]
    public async Task An_item_is_outdated_when_the_field_changed_after_the_review()
    {
        var (question, _) = QuestionWithSharedSupport();
        var review = _context.AwaitingReview(question, corrected =>
        {
            corrected.Statement.Text = "<p>Enunciado</p>";
            corrected.Alternatives[0].Text = "Primeira";
        });
        question.Statement = "<p>Editado à mão</p>";

        var detail = (await Get(review)).Detail!;

        Assert.Equal(QuestionReviewItemState.Outdated, detail.Items.Single(item => item.Field == "statement").State);
        Assert.Equal(QuestionReviewItemState.Pending, detail.Items.Single(item => item.Field == "alternative:A").State);
    }

    [Fact]
    public async Task Decided_items_show_who_decided()
    {
        var (question, _) = QuestionWithSharedSupport();
        var review = _context.AwaitingReview(question, corrected =>
        {
            corrected.Statement.Text = "<p>Enunciado</p>";
            corrected.Alternatives[1].Text = "Segunda";
        });
        var fields = new[] { "statement", "alternative:B" };
        review.Decide("statement", ReviewDecision.Rejected, "ana", fields, DateTime.UtcNow);

        var item = (await Get(review)).Detail!.Items.Single(candidate => candidate.Field == "statement");

        Assert.Equal(QuestionReviewItemState.Rejected, item.State);
        Assert.Equal("ana", item.DecidedBy);
    }

    [Fact]
    public async Task Pending_and_failed_reviews_have_no_items_and_do_not_read_the_bucket()
    {
        var notice = _context.AddPublicNotice();
        var pending = _context.AddReview(_context.AddQuestion(notice));
        var failed = _context.AddReview(_context.AddQuestion(notice), review => review.Expire(DateTime.UtcNow));
        _context.Storage.FailReads = true;

        foreach (var review in new[] { pending, failed })
        {
            var detail = (await Get(review)).Detail!;
            Assert.Empty(detail.Items);
            Assert.Empty(detail.Defects);
            Assert.Equal(string.Empty, detail.Summary);
        }
        Assert.Equal("timeout", (await Get(failed)).Detail!.Error);
    }

    [Fact]
    public async Task Missing_review_question_or_record_are_reported()
    {
        Assert.Equal(QuestionReviewDetailError.ReviewNotFound,
            (await Handler().HandleAsync(new GetQuestionReviewDetailQuery(Guid.NewGuid()))).Error);

        var (question, _) = QuestionWithSharedSupport();
        var review = _context.AwaitingReview(question, corrected => corrected.Statement.Text = "x");
        _context.Storage.FailReads = true;
        Assert.Equal(QuestionReviewDetailError.RecordUnavailable, (await Get(review)).Error);

        _context.Questions.Items.Remove(question);
        Assert.Equal(QuestionReviewDetailError.QuestionNotFound, (await Get(review)).Error);
    }

    // ---- Prompts used (#49) ----

    private string RecordKey(QuestionReviewRequest review)
        => _context.Storage.BuildJsonKey("ai", "question-review", review.Id.ToString());

    [Fact]
    public async Task Shows_the_prompts_of_the_record_in_the_order_sent()
    {
        var (question, _) = QuestionWithSharedSupport();
        var review = _context.AwaitingReview(question, corrected => corrected.Statement.Text = "x");
        var record = System.Text.Json.Nodes.JsonNode.Parse(_context.Storage.Objects[RecordKey(review)])!;
        record["promptName"] = "review-question";
        record["promptHash"] = "aaa";
        record["complements"] = System.Text.Json.Nodes.JsonNode.Parse(
            """[{"promptName":"c2","title":"Second","promptHash":"bbb"},{"promptName":"c1","title":"First","promptHash":"ccc"}]""");
        _context.Storage.Objects[RecordKey(review)] = record.ToJsonString();

        var prompts = (await Get(review)).Detail!.Prompts!;

        Assert.Equal(("review-question", "aaa"), (prompts.Name, prompts.Hash));
        Assert.Equal([new QuestionReviewPromptComplement("Second", "bbb"), new QuestionReviewPromptComplement("First", "ccc")],
            prompts.Complements);
    }

    [Fact]
    public async Task Records_older_than_the_complements_used_only_the_default_prompt()
    {
        var (question, _) = QuestionWithSharedSupport();
        var review = _context.AwaitingReview(question, corrected => corrected.Statement.Text = "x");
        var record = System.Text.Json.Nodes.JsonNode.Parse(_context.Storage.Objects[RecordKey(review)])!.AsObject();
        Assert.True(record.Remove("complements"));
        Assert.True(record.Remove("instructions"));
        _context.Storage.Objects[RecordKey(review)] = record.ToJsonString();

        Assert.Empty((await Get(review)).Detail!.Prompts!.Complements);
    }

    [Fact]
    public async Task Without_a_record_there_are_no_prompts()
        => Assert.Null((await Get(_context.AddReview(_context.AddQuestion(_context.AddPublicNotice())))).Detail!.Prompts);
}

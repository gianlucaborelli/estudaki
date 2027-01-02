using System.Text.Json;
using Estudaki.Modules.Questions.Application.Commands;
using Estudaki.Modules.Questions.Application.DTOs;
using Estudaki.Modules.Questions.Application.Queries.GetQuestionById;
using Estudaki.Modules.Questions.Application.Queries.GetQuestionsByExamId;
using Estudaki.Modules.Questions.Domain.Duplicates;
using Estudaki.Modules.Questions.Domain.Entities;
using Estudaki.Modules.Questions.Infrastructure.Data.Mappings;
using Estudaki.Modules.Questions.Tests.Fakes;
using Microsoft.Extensions.Logging.Abstractions;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using static Estudaki.Modules.Questions.Tests.DuplicateQuestions;

namespace Estudaki.Modules.Questions.Tests;

/// <summary>Issue #51: the reviewed mark belongs to the question and only changes on purpose.</summary>
public class QuestionReviewedMarkTests
{
    private readonly FakeQuestionRepository _questions = new();
    private readonly FakePublicNoticeRepository _notices = new();
    private readonly FakeQuestionSupportRepository _supports = new();

    public QuestionReviewedMarkTests() => _notices.Add(Notice("exam-a", "exam-b"));

    private Question Add(bool isReviewed)
    {
        var question = Question("1", "exam-a", 5, isPublished: true);
        question.Exams.Add(Exam("exam-b", 8));
        question.IsReviewed = isReviewed;
        _questions.Add(question);
        return question;
    }

    private async Task Update(bool? reviewed, QuestionDto? dto = null)
    {
        dto ??= new QuestionDto();
        dto.QuestionId = Id("1");
        dto.ExamId = "exam-a";
        dto.Statement = "<p>New</p>";
        dto.QuestionNumber = 5;
        var result = await new UpdateQuestionCommandHandler(new UpdateQuestionCommandValidator(), _questions)
            .HandleAsync(new UpdateQuestionCommand(dto, reviewed));
        Assert.True(result.Success);
    }

    private async Task<QuestionDto> Listed(string examId)
        => Assert.Single((await new GetQuestionsByExamIdQueryHandler(_questions, _supports, _notices)
            .HandleAsync(new GetQuestionsByExamIdQuery(examId))).Items);

    [Theory]
    [InlineData(false, null, false)]
    [InlineData(false, true, true)]
    [InlineData(false, false, false)]
    [InlineData(true, null, true)]
    [InlineData(true, true, true)]
    [InlineData(true, false, false)]
    public async Task Updating_changes_the_mark_only_when_asked_and_shows_it_in_every_exam(bool before, bool? reviewed, bool expected)
    {
        Add(before);

        await Update(reviewed);

        Assert.Equal("<p>New</p>", _questions.Items[0].Statement);
        Assert.Equal(expected, (await Listed("exam-a")).IsReviewed);
        Assert.Equal(expected, (await Listed("exam-b")).IsReviewed);
    }

    // The dialog sends back the whole question as it was when opened: it may be outdated.
    [Fact]
    public async Task The_mark_inside_the_question_sent_is_ignored()
    {
        Add(isReviewed: true);

        await Update(null, new QuestionDto { IsReviewed = false });

        Assert.True(_questions.Items[0].IsReviewed);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Nullifying_does_not_change_the_mark(bool nullified)
    {
        Add(isReviewed: true);

        await Update(null, new QuestionDto { IsNullified = nullified });

        Assert.True(_questions.Items[0].IsReviewed);
        Assert.Equal(nullified, _questions.Items[0].IsNullified);
    }

    [Fact]
    public async Task Marking_does_not_change_whether_it_is_nullified()
    {
        Add(isReviewed: false).IsNullified = true;

        await Update(true);

        Assert.True(_questions.Items[0].IsNullified);
    }

    [Theory]
    [InlineData(true, true)]
    [InlineData(false, false)]
    [InlineData(null, false)]
    public async Task Creating_marks_the_question_only_when_asked(bool? reviewed, bool expected)
    {
        var result = await new CreateQuestionCommandHandler(new AddNewQuestionIntoExamCommandValidator(), _questions, _notices)
            .HandleAsync(new CreateQuestionCommand(
                new QuestionDto { PublicNoticeId = NoticeId, ExamId = "exam-a", IsReviewed = true, Statement = "<p>New</p>", QuestionNumber = 1 }, reviewed));

        Assert.True(result.Success);
        Assert.Equal(expected, Assert.Single(_questions.Items).IsReviewed);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Linking_the_question_to_another_exam_keeps_the_mark(bool isReviewed)
    {
        var question = Question("1", "exam-a", 5);
        question.IsReviewed = isReviewed;
        _questions.Add(question);

        var result = await new AddExistingQuestionIntoExamCommandHandler(
                new AddExistingQuestionIntoExamCommandValidator(), _questions, _notices)
            .HandleAsync(new AddExistingQuestionIntoExamCommand(
                new QuestionDto { QuestionId = Id("1"), PublicNoticeId = NoticeId }, "exam-b"));

        Assert.True(result.Success);
        Assert.Equal(2, question.Exams.Count);
        Assert.Equal(isReviewed, _questions.Items[0].IsReviewed);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Unifying_keeps_the_mark_of_the_kept_question(bool isReviewed)
    {
        var kept = Question("1", "exam-a", 5);
        kept.IsReviewed = isReviewed;
        var removed = Question("2", "exam-b", 8);
        removed.IsReviewed = !isReviewed;
        _questions.Add(kept);
        _questions.Add(removed);

        var result = await new UnifyQuestionCommandHandler(new UnifyQuestionCommandValidator(), _questions, _notices,
                NullLogger<UnifyQuestionCommandHandler>.Instance)
            .HandleAsync(new UnifyQuestionCommand(NoticeId, kept.Id,
                [new QuestionToUnify(kept.Id, QuestionContentHash.Of(kept)), new QuestionToUnify(removed.Id, QuestionContentHash.Of(removed))],
                [], "user-1"));

        Assert.Null(result.Error);
        Assert.Equal(isReviewed, Assert.Single(_questions.Items).IsReviewed);
    }

    [Fact]
    public void A_question_stored_before_the_mark_existed_is_not_reviewed()
    {
        MongoDbMappings.RegisterMappings();
        var document = Question("1", "exam-a", 5).ToBsonDocument();
        Assert.True(document.Contains("IsReviewed"), document.ToJson());
        document.Remove("IsReviewed");

        Assert.False(BsonSerializer.Deserialize<Question>(document).IsReviewed);
    }

    [Fact]
    public async Task The_public_question_does_not_expose_the_mark()
    {
        Add(isReviewed: true);
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);

        var published = await new GetQuestionByIdQueryHandler(_questions, _notices, _supports).HandleAsync(new GetQuestionByIdQuery(Id("1")));

        Assert.NotNull(published);
        Assert.DoesNotContain("isReviewed", JsonSerializer.Serialize(published, options));
        Assert.Contains("\"isReviewed\":true", JsonSerializer.Serialize(await Listed("exam-a"), options));
    }
}

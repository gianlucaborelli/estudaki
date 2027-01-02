using Estudaki.Api.Controllers.Backoffice;
using Estudaki.Commons.Core.CQRS;
using Estudaki.Infrastructure.Crosscutting.Errors;
using Estudaki.Modules.Questions.Application.Commands;
using Estudaki.Modules.Questions.Application.DTOs;
using Estudaki.Modules.Questions.Tests.Fakes;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using static Estudaki.Modules.Questions.Tests.DuplicateQuestions;
using static Estudaki.Modules.Questions.Tests.QuestionReviewsControllerTests;

namespace Estudaki.Modules.Questions.Tests;

/// <summary>Issue #51: a refused question save must answer with an error, never 200.</summary>
public class ExamsControllerTests
{
    private readonly FakeDispatcher _dispatcher = new();
    private readonly FakeQuestionRepository _questions = new();
    private readonly FakePublicNoticeRepository _notices = new();
    private readonly FakeQuestionSupportRepository _supports = new();
    private readonly InMemoryFileStorage _storage = new();
    private readonly ExamsController _controller;

    public ExamsControllerTests()
    {
        _notices.Add(Notice("exam-a", "exam-b"));
        _questions.Add(Question("1", "exam-a", 5));
        _dispatcher.Handle = command => command switch
        {
            UpdateQuestionCommand update => new UpdateQuestionCommandHandler(new UpdateQuestionCommandValidator(), _questions)
                .HandleAsync(update).GetAwaiter().GetResult(),
            CreateQuestionCommand create => new CreateQuestionCommandHandler(
                new AddNewQuestionIntoExamCommandValidator(), _questions, _notices).HandleAsync(create).GetAwaiter().GetResult(),
            CreateQuestionSupportCommand create => new CreateQuestionSupportCommandHandler(
                new CreateQuestionSupportCommandValidator(), _supports, _notices).HandleAsync(create).GetAwaiter().GetResult(),
            UpdateQuestionSupportCommand update => new UpdateQuestionSupportCommandHandler(
                new UpdateQuestionSupportCommandValidator(), _supports).HandleAsync(update).GetAwaiter().GetResult(),
            UploadQuestionImagesCommand upload => new UploadQuestionImagesCommandHandler(
                new UploadQuestionImagesCommandValidator(), _notices, _storage).HandleAsync(upload).GetAwaiter().GetResult(),
            UploadExamFilesCommand upload => new UploadExamFilesCommandHandler(
                new UploadExamFilesCommandValidator(), _notices, _questions, _storage).HandleAsync(upload).GetAwaiter().GetResult(),
            _ => throw new NotSupportedException()
        };
        _controller = new ExamsController(_dispatcher, _dispatcher);
        SignIn(_controller);
    }

    private Task<IActionResult> Update(string questionId, string examId)
        => _controller.UpdateQuestion(NoticeId, examId, questionId,
            new UpdateQuestionCommand(new QuestionDto { QuestionId = questionId, ExamId = examId, Statement = "<p>New</p>", QuestionNumber = 5 }));

    private Task<IActionResult> Create(string noticeId, string examId)
        => _controller.CreateQuestion(noticeId, examId, new CreateQuestionCommand(new QuestionDto { Statement = "<p>New</p>", QuestionNumber = 5 }));

    private static void AssertProblem(int status, string code, IActionResult result)
    {
        Assert.Equal(status, Assert.IsType<ApiErrorResult>(result).StatusCode);
        Assert.Equal(code, Code(result));
    }

    [Fact]
    public async Task Saving_answers_200()
    {
        Assert.True(Assert.IsType<CommandResult>(Assert.IsType<OkObjectResult>(await Update(Id("1"), "exam-a")).Value).Success);
        Assert.IsType<OkObjectResult>(await Create(NoticeId, "exam-b"));
        Assert.Equal(2, _questions.Items.Count);
    }

    [Fact]
    public async Task Updating_a_missing_question_is_404()
        => AssertProblem(404, "question.not_found", await Update(Id("9"), "exam-a"));

    [Fact]
    public async Task Updating_a_question_that_is_not_in_the_exam_is_404()
    {
        AssertProblem(404, "exam.not_found", await Update(Id("1"), "exam-b"));
        Assert.Equal(Statement, _questions.Items[0].Statement);
    }

    [Theory]
    [InlineData("other", "exam-a", "public_notice.not_found")]
    [InlineData(NoticeId, "other", "exam.not_found")]
    public async Task Creating_in_a_missing_notice_or_exam_is_404(string noticeId, string examId, string code)
    {
        AssertProblem(404, code, await Create(noticeId, examId));
        Assert.Single(_questions.Items);
    }

    [Fact]
    public async Task A_body_without_question_is_400()
    {
        AssertProblem(400, "validation.failed", await _controller.UpdateQuestion(NoticeId, "exam-a", Id("1"), new UpdateQuestionCommand(null!)));
        AssertProblem(400, "validation.failed", await _controller.CreateQuestion(NoticeId, "exam-a", new CreateQuestionCommand(null!)));
    }

    [Fact]
    public async Task An_empty_exam_is_400()
        => AssertProblem(400, "validation.failed", await Create(NoticeId, ""));

    // ---- Support texts (issue #3: a failure used to be answered with 200) ----

    [Fact]
    public async Task Updating_a_missing_support_is_404()
        => AssertProblem(404, "question_support.not_found", await _controller.UpdateQuestionSupport(
            NoticeId, new UpdateQuestionSupportCommand(new QuestionSupportDto { Id = "missing", Content = "<p>Text</p>" })));

    [Fact]
    public async Task Creating_a_support_in_a_missing_notice_is_404()
        => AssertProblem(404, "public_notice.not_found", await _controller.CreateQuestionSupport(
            "other", new CreateQuestionSupportCommand(new QuestionSupportDto { Content = "<p>Text</p>" }, "")));

    [Fact]
    public async Task Saving_a_support_answers_200_with_the_result()
    {
        var created = await _controller.CreateQuestionSupport(
            NoticeId, new CreateQuestionSupportCommand(new QuestionSupportDto { Content = "<p>Text</p>" }, ""));

        Assert.True(Assert.IsType<CommandResult>(Assert.IsType<OkObjectResult>(created).Value).Success);
        Assert.Single(_supports.Items);
    }

    // ---- Uploads ----

    private static FormFile File(byte[] content) => new(new MemoryStream(content), 0, content.Length, "file", "file");

    private Task<IActionResult> UploadImage(string noticeId)
        => _controller.UploadImagensFromPublicNoticeId(
            noticeId, File([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 0x0D]));

    private Task<IActionResult> UploadExam(string noticeId)
        => _controller.UploadExamFiles(noticeId, "exam-a",
            new UploadExamFilesCommand("", "", File([.. "%PDF-1.7\n"u8]), File([.. "%PDF-1.7\n"u8])));

    [Fact]
    public async Task Uploading_to_a_missing_notice_is_404()
    {
        AssertProblem(404, "public_notice.not_found", await UploadImage("other"));
        AssertProblem(404, "public_notice.not_found", await UploadExam("other"));
    }

    [Fact]
    public async Task A_storage_failure_is_502()
    {
        _storage.Fails = true;

        AssertProblem(502, "storage.upload_failed", await UploadImage(NoticeId));
        AssertProblem(502, "storage.upload_failed", await UploadExam(NoticeId));
    }

    // ---- IndexNow ----

    [Theory]
    [InlineData(ResubmitQuestionToIndexNowResult.NotFound, 404, "question.not_found")]
    [InlineData(ResubmitQuestionToIndexNowResult.NoticeNotPublished, 409, "public_notice.not_published")]
    [InlineData(ResubmitQuestionToIndexNowResult.AlreadySubmitted, 409, "index_now.already_confirmed")]
    [InlineData(ResubmitQuestionToIndexNowResult.QueueUnavailable, 503, "index_now.queue_unavailable")]
    public async Task Each_resubmission_failure_has_its_code(ResubmitQuestionToIndexNowResult outcome, int status, string code)
    {
        _dispatcher.Handle = _ => outcome;

        AssertProblem(status, code, await _controller.ResubmitQuestionToIndexNow(NoticeId, Id("1"), default));
    }

    [Fact]
    public async Task A_malformed_id_is_404()
    {
        AssertProblem(404, "question.not_found", await _controller.ResubmitQuestionToIndexNow(NoticeId, "x", default));
        AssertProblem(404, "public_notice.not_found", await _controller.PublishPublicNotice("x", default));
    }
}

using Estudaki.Api.Controllers.Backoffice;
using Estudaki.Commons.Core.CQRS;
using Estudaki.Modules.Questions.Application.Commands;
using Estudaki.Modules.Questions.Application.DTOs;
using Estudaki.Modules.Questions.Tests.Fakes;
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
            _ => throw new NotSupportedException()
        };
        _controller = new ExamsController(_dispatcher, _dispatcher);
        SignIn(_controller);
    }

    private Task<IActionResult> Update(string questionId, string examId)
        => _controller.UpdateQuestion(NoticeId, examId, questionId,
            new UpdateQuestionCommand(new QuestionDto { QuestionId = questionId, ExamId = examId, Statement = "<p>New</p>" }));

    private Task<IActionResult> Create(string noticeId, string examId)
        => _controller.CreateQuestion(noticeId, examId, new CreateQuestionCommand(new QuestionDto { Statement = "<p>New</p>" }));

    private static void AssertProblem(int status, string code, IActionResult result)
    {
        var problem = Assert.IsType<ObjectResult>(result);
        Assert.Equal(status, problem.StatusCode);
        Assert.Equal(code, Code(result));
        Assert.True(Assert.IsType<ProblemDetails>(problem.Value).Extensions.ContainsKey("traceId"));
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
}

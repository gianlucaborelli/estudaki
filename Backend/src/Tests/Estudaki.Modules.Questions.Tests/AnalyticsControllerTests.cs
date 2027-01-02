using Estudaki.Api.Controllers;
using Estudaki.Commons.Core.CQRS;
using Estudaki.Infrastructure.Crosscutting.Errors;
using Estudaki.Modules.Analytics.Application.Commands;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;

namespace Estudaki.Modules.Questions.Tests;

/// <summary>
/// Issue #21: a resposta de um evento diz ao site se ele foi ligado a uma sessão ativa, para que o
/// site crie uma sessão nova quando a anterior se perdeu.
/// </summary>
public class AnalyticsControllerTests
{
    private const string QuestionId = "507f1f77bcf86cd799439011";

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task View_response_reports_whether_the_session_was_active(bool active)
    {
        var controller = CreateController(new EventResult(active), sessionCookie: Guid.NewGuid());

        var result = await controller.RegisterQuestionView(
            QuestionId, new RegisterQuestionViewRequest("Direct"), CancellationToken.None);

        var body = Assert.IsType<AnalyticsEventResponse>(Assert.IsType<OkObjectResult>(result).Value);
        Assert.Equal(active, body.SessionActive);
        var cookie = Assert.Single(controller.Response.Headers.SetCookie);
        Assert.StartsWith(active ? "session_id=" : "session_id=;", cookie);
    }

    [Fact]
    public async Task Attempt_without_session_cookie_reports_no_session()
    {
        var controller = CreateController(new EventResult(false), sessionCookie: null);

        var result = await controller.RegisterQuestionAttempt(
            QuestionId, new RegisterQuestionAttemptRequest("A"), CancellationToken.None);

        var body = Assert.IsType<AnalyticsEventResponse>(Assert.IsType<OkObjectResult>(result).Value);
        Assert.False(body.SessionActive);
        Assert.Equal(0, controller.Response.Headers.SetCookie.Count);
    }

    // ---- Errors (issue #3) ----

    [Fact]
    public async Task Invalid_events_answer_the_contract()
    {
        var controller = CreateController(new EventResult(false), sessionCookie: null);

        var context = Assert.IsType<ApiErrorResult>(await controller.RegisterQuestionView(
            QuestionId, new RegisterQuestionViewRequest("Nowhere"), default));
        Assert.Equal(["context"], context.FieldErrors!.Keys);

        var option = Assert.IsType<ApiErrorResult>(await controller.RegisterQuestionAttempt(
            QuestionId, new RegisterQuestionAttemptRequest("Z"), default));
        Assert.Equal(["optionSelected"], option.FieldErrors!.Keys);

        var question = Assert.IsType<ApiErrorResult>(await controller.RegisterQuestionAttempt(
            "x", new RegisterQuestionAttemptRequest("A"), default));
        Assert.Equal("question.not_found", question.Definition.Code);
    }

    [Fact]
    public async Task An_invalid_period_of_the_dashboard_answers_the_code()
    {
        var controller = new Estudaki.Api.Controllers.Backoffice.AnalyticsController(new OptionsQueryDispatcher());
        var inverted = new Estudaki.Api.Controllers.Backoffice.AnalyticsPeriodRequest
        {
            From = new DateOnly(2026, 12, 31),
            To = new DateOnly(2026, 12, 1)
        };

        Assert.Equal("analytics.invalid_period",
            Assert.IsType<ApiErrorResult>((await controller.GetVisits(inverted, default)).Result).Definition.Code);
        Assert.Equal("analytics.invalid_period",
            Assert.IsType<ApiErrorResult>((await controller.GetQuestions(inverted, default)).Result).Definition.Code);
    }

    private static AnalyticsController CreateController(EventResult eventResult, Guid? sessionCookie)
    {
        var controller = new AnalyticsController(
            new FixedCommandDispatcher(ResultBuilder.With(eventResult)),
            new OptionsQueryDispatcher(),
            new TestEnvironment());
        var httpContext = new DefaultHttpContext();
        if (sessionCookie is { } id)
            httpContext.Request.Headers.Cookie = $"session_id={id:D}";
        controller.ControllerContext = new ControllerContext { HttpContext = httpContext };
        return controller;
    }

    private sealed class ResultBuilder : CommandHandler
    {
        public static CommandResult With(object data) => new ResultBuilder().Result(data);
    }

    private sealed class FixedCommandDispatcher(CommandResult result) : ICommandDispatcher
    {
        public Task DispatchAsync<TCommand>(TCommand command, CancellationToken cancellationToken = default)
            where TCommand : ICommand => throw new NotSupportedException();

        public Task<TResult> DispatchAsync<TCommand, TResult>(TCommand command, CancellationToken cancellationToken = default)
            where TCommand : ICommand<TResult> => Task.FromResult((TResult)(object)result);
    }

    private sealed class OptionsQueryDispatcher : IQueryDispatcher
    {
        public Task<TResult> DispatchAsync<TQuery, TResult>(TQuery query, CancellationToken cancellationToken = default)
            where TQuery : IQuery<TResult>
            => Task.FromResult((TResult)(object)new List<string> { "A", "B" });
    }

    private sealed class TestEnvironment : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = Environments.Development;
        public string ApplicationName { get; set; } = "Tests";
        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}

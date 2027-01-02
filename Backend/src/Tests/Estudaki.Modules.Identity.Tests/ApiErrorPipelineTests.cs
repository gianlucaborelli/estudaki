using System.Diagnostics;
using System.Net;
using System.Text.Json;
using Estudaki.Commons.Core.CQRS;
using Estudaki.Commons.Core.Errors;
using Estudaki.Infrastructure.Crosscutting.Errors;
using Estudaki.Modules.Questions.Application.Errors;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Estudaki.Modules.Identity.Tests;

/// <summary>Issue #3: whatever fails, the API answers Problem Details with a code, a trace id and a text for the user.</summary>
public sealed class ApiErrorPipelineTests : IDisposable
{
    private readonly ApiErrorHost _api = new(Endpoints);

    public void Dispose() => _api.Dispose();

    private sealed class FailingHandler : CommandHandler
    {
        public CommandResult BusinessAndValidation()
        {
            AddValidationError("Question.ExamId", QuestionMessages.ExamRequired);
            AddError(QuestionErrors.ExamNotFound);
            return Result();
        }

        public CommandResult Validation()
        {
            AddValidationError("Question.ExamId", QuestionMessages.ExamRequired);
            return Result();
        }
    }

    private sealed class TestController : ControllerBase;

    private static Task Execute(HttpContext context, Func<ControllerBase, ApiErrorResult> error)
        => error(new TestController()).ExecuteResultAsync(new ActionContext(context, new RouteData(), new()));

    private static void Endpoints(IEndpointRouteBuilder routes)
    {
        routes.MapGet("/business", context => Execute(context, controller => controller.Failure(new FailingHandler().BusinessAndValidation())));
        routes.MapGet("/validation", context => Execute(context, controller => controller.Failure(new FailingHandler().Validation())));
        routes.MapGet("/extension", context => Execute(context, controller => controller.Error(
            QuestionErrors.UnificationSameExam, new Dictionary<string, object?> { ["questionIds"] = new[] { "q1" } })));
        routes.MapGet("/unavailable", context => Execute(context, controller => controller.Error(QuestionErrors.IndexNowQueueUnavailable)));
        routes.MapGet("/exception", _ => throw new InvalidOperationException("secret detail"));
        routes.MapGet("/validation-exception", _ => throw new ValidationException(
            [new ValidationFailure("Changes[0].Decision", "Texto."), new ValidationFailure("", "Geral.")]));
        routes.MapGet("/too-large", _ => throw new BadHttpRequestException("secret detail", StatusCodes.Status413PayloadTooLarge));
        routes.MapGet("/teapot", context => { context.Response.StatusCode = 418; return Task.CompletedTask; });
        routes.MapGet("/signed-in", () => "ok").RequireAuthorization();
        routes.MapGet("/forbidden", () => Results.Forbid());
        routes.MapGet("/started", async context =>
        {
            await context.Response.WriteAsync("partial");
            await context.Response.Body.FlushAsync();
            throw new InvalidOperationException("after the start");
        });
    }

    private async Task<JsonElement> AssertProblem(string path, int status, string code, string? accept = null)
    {
        var (response, problem) = await _api.SendAsync(HttpMethod.Get, path, accept: accept);

        Assert.Equal(status, (int)response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal(["pt-BR"], response.Content.Headers.ContentLanguage);
        Assert.Equal("about:blank", problem.GetProperty("type").GetString());
        Assert.Equal(status, problem.GetProperty("status").GetInt32());
        Assert.Equal(path, problem.GetProperty("instance").GetString());
        Assert.Equal(code, problem.GetProperty("code").GetString());
        Assert.NotEmpty(problem.GetProperty("traceId").GetString()!);
        Assert.NotEmpty(problem.GetProperty("title").GetString()!);
        Assert.NotEmpty(problem.GetProperty("detail").GetString()!);
        return problem;
    }

    [Fact]
    public async Task A_business_error_comes_before_the_validation_ones()
    {
        var problem = await AssertProblem("/business", 404, "exam.not_found");

        Assert.Equal("A prova não existe mais ou a questão não está nela.", problem.GetProperty("detail").GetString());
        Assert.False(problem.TryGetProperty("errors", out _));
        Assert.Empty(_api.Logs.Errors);
    }

    [Fact]
    public async Task Validation_errors_are_by_json_field()
    {
        var problem = await AssertProblem("/validation", 400, "validation.failed");

        Assert.Equal("Informe a prova.", problem.GetProperty("errors").GetProperty("question.examId")[0].GetString());
    }

    [Fact]
    public async Task A_thrown_validation_is_answered_the_same_way()
    {
        var errors = (await AssertProblem("/validation-exception", 400, "validation.failed")).GetProperty("errors");

        Assert.Equal("Texto.", errors.GetProperty("changes[0].decision")[0].GetString());
        Assert.Equal("Geral.", errors.GetProperty("request")[0].GetString());
        Assert.Empty(_api.Logs.Errors);
    }

    [Fact]
    public async Task Extensions_are_kept()
        => Assert.Equal("q1", (await AssertProblem("/extension", 409, "question_unification.same_exam"))
            .GetProperty("questionIds")[0].GetString());

    [Fact]
    public async Task An_exception_is_logged_and_never_shown()
    {
        var problem = await AssertProblem("/exception", 500, "server.error");

        Assert.DoesNotContain("secret", problem.GetRawText());
        var entry = Assert.Single(_api.Logs.Errors);
        Assert.Equal("secret detail", entry.Exception?.Message);
        Assert.Contains(problem.GetProperty("traceId").GetString()!, entry.Message);
    }

    [Fact]
    public async Task A_failure_of_the_server_is_logged_with_its_code()
    {
        var problem = await AssertProblem("/unavailable", 503, "index_now.queue_unavailable");

        var entry = Assert.Single(_api.Logs.Errors);
        Assert.Contains("index_now.queue_unavailable", entry.Message);
        Assert.Contains(problem.GetProperty("traceId").GetString()!, entry.Message);
    }

    [Theory]
    [InlineData("/too-large", 413, "request.too_large")]
    [InlineData("/teapot", 418, "request.invalid")]
    [InlineData("/nowhere", 404, "route.not_found")]
    [InlineData("/signed-in", 401, "auth.required")]
    [InlineData("/forbidden", 403, "auth.forbidden")]
    [InlineData("/api/identity/me", 401, "auth.required")]
    [InlineData("/api/exams", 401, "auth.required")]
    public async Task An_error_without_a_body_gets_one(string path, int status, string code)
    {
        await AssertProblem(path, status, code);
        Assert.Null((await _api.SendAsync(HttpMethod.Get, path)).Response.Headers.Location);
    }

    [Fact]
    public async Task Method_and_media_type_keep_the_status_of_the_framework()
    {
        var (method, methodProblem) = await _api.SendAsync(HttpMethod.Delete, "/exception");
        Assert.Equal(HttpStatusCode.MethodNotAllowed, method.StatusCode);
        Assert.Equal("request.method_not_allowed", methodProblem.GetProperty("code").GetString());

        var (media, mediaProblem) = await _api.SendAsync(HttpMethod.Post, "/api/contacts", "x", contentType: "text/plain");
        Assert.Equal(HttpStatusCode.UnsupportedMediaType, media.StatusCode);
        Assert.Equal("request.unsupported_media_type", mediaProblem.GetProperty("code").GetString());
    }

    [Theory]
    [InlineData("text/html")]
    [InlineData("text/event-stream")]
    public async Task The_format_does_not_depend_on_accept(string accept)
    {
        await AssertProblem("/exception", 500, "server.error", accept);
        await AssertProblem("/nowhere", 404, "route.not_found", accept);
        await AssertProblem("/business", 404, "exam.not_found", accept);
    }

    [Fact]
    public async Task The_trace_id_is_the_one_of_the_activity()
    {
        using var listener = new ActivityListener
        {
            ShouldListenTo = source => source.Name == "Microsoft.AspNetCore",
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllData
        };
        ActivitySource.AddActivityListener(listener);
        const string trace = "0af7651916cd43dd8448eb211c80319c";
        var request = new HttpRequestMessage(HttpMethod.Get, "/exception");
        request.Headers.Add("traceparent", $"00-{trace}-b7ad6b7169203331-01");

        var body = await (await _api.Client.SendAsync(request)).Content.ReadAsStringAsync();

        Assert.Equal(trace, JsonDocument.Parse(body).RootElement.GetProperty("traceId").GetString());
    }

    [Fact]
    public async Task A_response_already_started_is_not_rewritten()
    {
        await Assert.ThrowsAnyAsync<Exception>(async () =>
        {
            var response = await _api.Client.GetAsync("/started", HttpCompletionOption.ResponseHeadersRead);
            await response.Content.ReadAsStringAsync();
        });

        Assert.Contains(_api.Logs.Errors, entry => entry.Exception?.Message == "after the start");
    }

    [Fact]
    public void The_business_error_is_not_in_the_json_of_the_result()
        => Assert.False(JsonSerializer.SerializeToElement(new FailingHandler().BusinessAndValidation(), JsonSerializerOptions.Web)
            .TryGetProperty("error", out _));

    [Fact]
    public void A_repeated_code_stops_the_startup()
        => Assert.ThrowsAny<InvalidOperationException>(() => new ApiErrorHost(services: services => services.AddSingleton(
            new ErrorCatalog(QuestionErrorCatalog.Instance.Resources, [QuestionErrors.QuestionNotFound], []))));
}

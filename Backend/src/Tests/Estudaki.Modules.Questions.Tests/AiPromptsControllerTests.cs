using System.Reflection;
using System.Security.Claims;
using System.Text.Json;
using Estudaki.Api.Controllers.Backoffice;
using Estudaki.Modules.Ai.Application.Prompts;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using static Estudaki.Modules.Questions.Tests.QuestionReviewsControllerTests;

namespace Estudaki.Modules.Questions.Tests;

/// <summary>The prompt endpoints (#42) live in the API, tested here with the other API controllers.</summary>
public class AiPromptsControllerTests
{
    private const string Name = "review-question";
    private static readonly string Hash = new('a', 64);
    private static readonly DateTime Now = new(2026, 12, 30, 10, 0, 0, DateTimeKind.Utc);

    private static readonly AIPromptDetailDto Detail = new(
        Name, "description", "QuestionReview", "InUse", Hash, Now, "ana@example.com", "text", 4, true, 50_000);

    private readonly FakeDispatcher _dispatcher = new();
    private readonly AiPromptsController _controller;

    public AiPromptsControllerTests()
    {
        _controller = new AiPromptsController(_dispatcher, _dispatcher);
        SignIn(_controller);
        ((ClaimsIdentity)_controller.User.Identity!).AddClaim(new Claim(ClaimTypes.Name, "ana@example.com"));
    }

    private static JsonElement Json(IActionResult result)
        => JsonSerializer.SerializeToElement(Assert.IsAssignableFrom<ObjectResult>(result).Value, JsonSerializerOptions.Web);

    private static void AssertProblem(IActionResult result, int status, string code)
    {
        Assert.Equal(status, Assert.IsType<ObjectResult>(result).StatusCode);
        Assert.Equal(code, Code(result));
        Assert.True(((ProblemDetails)((ObjectResult)result).Value!).Extensions.ContainsKey("traceId"));
    }

    [Fact]
    public void Requires_the_backoffice_roles()
        => Assert.Equal("Admin,Backoffice", typeof(AiPromptsController).GetCustomAttribute<AuthorizeAttribute>()?.Roles);

    [Fact]
    public async Task Lists_the_prompts_with_text_enums()
    {
        IReadOnlyList<AIPromptSummaryDto> prompts = [new(Name, null, "QuestionReview", "InUse", Hash, Now, null)];
        _dispatcher.Handle = _ => prompts;

        var item = Json(await _controller.List(default))[0];

        Assert.Equal("InUse", item.GetProperty("status").GetString());
        Assert.Equal("QuestionReview", item.GetProperty("consultationType").GetString());
        Assert.Equal(Hash, item.GetProperty("currentHash").GetString());
        Assert.True(item.TryGetProperty("inUseSince", out _));
    }

    [Fact]
    public async Task Gets_a_prompt_or_answers_not_found()
    {
        _dispatcher.Handle = _ => Detail;
        Assert.Equal("text", Json(await _controller.Get(Name, default)).GetProperty("content").GetString());

        _dispatcher.Handle = _ => null;
        AssertProblem(await _controller.Get("nothing", default), 404, "ai_prompt.not_found");
    }

    [Theory]
    [InlineData("Review_Question")]
    [InlineData("review-question\n")]
    public async Task Malformed_name_never_reaches_the_application(string name)
    {
        AssertProblem(await _controller.Get(name, default), 400, "validation.failed");
        AssertProblem(await _controller.Save(name, new SaveAiPromptRequest("text", null, 0), default), 400, "validation.failed");
        AssertProblem(await _controller.Versions(name, default), 400, "validation.failed");
        AssertProblem(await _controller.Version(name, Hash, default), 400, "validation.failed");
        AssertProblem(await _controller.Revert(name, new RevertAiPromptRequest(Hash, 0), default), 400, "validation.failed");
        Assert.Empty(_dispatcher.Dispatched);
    }

    [Fact]
    public async Task Saves_with_the_name_of_who_is_signed_in()
    {
        _dispatcher.Handle = _ => new SaveAIPromptResult(null, "Created", Detail);

        var body = Json(await _controller.Save(Name, new SaveAiPromptRequest("text", "description", 3), default));

        Assert.Equal("Created", body.GetProperty("outcome").GetString());
        Assert.Equal(4, body.GetProperty("prompt").GetProperty("revision").GetInt64());
        Assert.Equal(new SaveAIPromptCommand(Name, "text", "description", 3, "ana@example.com"), Assert.Single(_dispatcher.Dispatched));
    }

    [Fact]
    public async Task Validation_errors_are_answered_by_field()
    {
        _dispatcher.Handle = _ => throw new ValidationException([new ValidationFailure("content", "Prompt content is required.")]);

        var result = await _controller.Save(Name, new SaveAiPromptRequest(null, null, null), default);

        AssertProblem(result, 400, "validation.failed");
        Assert.True(Json(result).GetProperty("errors").TryGetProperty("content", out _));
    }

    [Theory]
    [InlineData(AIPromptErrors.NotFound, 404)]
    [InlineData(AIPromptErrors.VersionNotFound, 404)]
    [InlineData(AIPromptErrors.ReadOnly, 409)]
    [InlineData(AIPromptErrors.AlreadyCurrent, 409)]
    [InlineData(AIPromptErrors.Conflict, 409)]
    public async Task Application_errors_have_a_status_and_a_code(string error, int status)
    {
        _dispatcher.Handle = request => request is SaveAIPromptCommand
            ? new SaveAIPromptResult(error, null, null)
            : new RevertAIPromptResult(error, null);

        AssertProblem(await _controller.Save(Name, new SaveAiPromptRequest("text", null, 0), default), status, error);
        AssertProblem(await _controller.Revert(Name, new RevertAiPromptRequest(Hash, 0), default), status, error);
    }

    [Fact]
    public async Task Shows_the_history_with_the_reason_as_text()
    {
        _dispatcher.Handle = _ => new AIPromptHistoryDto(Hash, 1, [],
            [new AIPromptChangeDto(null, Hash, "HistoryStart", Now, null)], []);
        Assert.Equal("HistoryStart",
            Json(await _controller.Versions(Name, default)).GetProperty("changes")[0].GetProperty("reason").GetString());

        _dispatcher.Handle = _ => null;
        AssertProblem(await _controller.Versions("nothing", default), 404, "ai_prompt.not_found");
    }

    [Fact]
    public async Task Gets_the_text_of_a_version()
    {
        _dispatcher.Handle = _ => new AIPromptVersionResult(null, new AIPromptVersionDto(Hash, "old text", Now, null, false));
        Assert.Equal("old text", Json(await _controller.Version(Name, Hash, default)).GetProperty("content").GetString());

        _dispatcher.Handle = _ => new AIPromptVersionResult(AIPromptErrors.VersionNotFound, null);
        AssertProblem(await _controller.Version(Name, Hash, default), 404, "ai_prompt.version_not_found");
        AssertProblem(await _controller.Version(Name, "ABC", default), 400, "validation.failed");
    }

    [Fact]
    public async Task Reverts_and_answers_the_prompt()
    {
        _dispatcher.Handle = _ => new RevertAIPromptResult(null, Detail);

        Assert.Equal(Name, Json(await _controller.Revert(Name, new RevertAiPromptRequest(Hash, 4), default)).GetProperty("name").GetString());
        Assert.Equal(new RevertAIPromptCommand(Name, Hash, 4, "ana@example.com"), Assert.Single(_dispatcher.Dispatched));

        _dispatcher.Handle = _ => throw new ValidationException([new ValidationFailure("hash", "Invalid hash.")]);
        var result = await _controller.Revert(Name, new RevertAiPromptRequest(null, null), default);
        AssertProblem(result, 400, "validation.failed");
        Assert.True(Json(result).GetProperty("errors").TryGetProperty("hash", out _));
    }
}

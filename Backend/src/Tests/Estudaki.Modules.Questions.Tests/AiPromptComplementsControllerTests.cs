using System.Reflection;
using System.Security.Claims;
using System.Text.Json;
using Estudaki.Api.Controllers.Backoffice;
using Estudaki.Modules.Ai.Application.Prompts;
using Estudaki.Modules.Ai.Application.Prompts.Complements;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;
using static Estudaki.Modules.Questions.Tests.QuestionReviewsControllerTests;

namespace Estudaki.Modules.Questions.Tests;

/// <summary>Endpoints of the complementary prompts (#49).</summary>
public class AiPromptComplementsControllerTests
{
    private const string Default = "review-question";
    private const string Name = "review-question-0f3c";
    private static readonly string Hash = new('a', 64);
    private static readonly DateTime Now = new(2027, 1, 1, 10, 0, 0, DateTimeKind.Utc);

    private static readonly AIPromptDetailDto Detail = new(Name, null, "QuestionReview", "InUse", Hash, Now, "ana@example.com",
        "text", 4, true, 50_000, new AIPromptComplementInfoDto(Default, "BarExam", "OAB", false));

    private static readonly AIPromptComplementCategoryDto Category =
        new("BarExam", 2, [new AIPromptComplementItemDto(Name, "OAB", true, Hash, Now, "ana", 1)]);

    private readonly FakeDispatcher _dispatcher = new();
    private readonly AiPromptComplementsController _controller;

    public AiPromptComplementsControllerTests()
    {
        _controller = new AiPromptComplementsController(_dispatcher, _dispatcher);
        SignIn(_controller);
        ((ClaimsIdentity)_controller.User.Identity!).AddClaim(new Claim(ClaimTypes.Name, "ana@example.com"));
    }

    private static JsonElement Json(IActionResult result)
        => JsonSerializer.SerializeToElement(Assert.IsAssignableFrom<ObjectResult>(result).Value, JsonSerializerOptions.Web);

    private static void AssertProblem(IActionResult result, int status, string code)
    {
        Assert.Equal(status, Assert.IsType<ObjectResult>(result).StatusCode);
        Assert.Equal(code, Code(result));
    }

    private Task<IActionResult> Create() => _controller.Create(new CreateAiPromptComplementRequest(Default, "BarExam", "OAB", "text", true), default);
    private Task<IActionResult> Save(string name = Name) => _controller.Save(name, new SaveAiPromptComplementRequest("OAB", "text", 3), default);
    private Task<IActionResult> SetActive(string name = Name) => _controller.SetActive(name, new SetAiPromptComplementActiveRequest(false, 3), default);
    private Task<IActionResult> Delete(string name = Name) => _controller.Delete(name, 3, default);
    private Task<IActionResult> Reorder() => _controller.Reorder(new ReorderAiPromptComplementsRequest(Default, "BarExam", [Name], 2), default);
    private Task<IActionResult> Preview() => _controller.Preview(Default, "BarExam", default);

    [Fact]
    public void Every_endpoint_requires_the_backoffice_roles()
    {
        var controller = typeof(AiPromptComplementsController);

        Assert.Equal("Admin,Backoffice", controller.GetCustomAttribute<AuthorizeAttribute>()?.Roles);
        Assert.Empty(controller.GetMethods().Where(method => method.IsDefined(typeof(AllowAnonymousAttribute), true)));
    }

    /// <summary>A literal segment wins over <c>{name}</c>, so "order" is never read as a name.</summary>
    [Fact]
    public void Reordering_has_its_own_route()
        => Assert.Equal("order", typeof(AiPromptComplementsController).GetMethod(nameof(AiPromptComplementsController.Reorder))!
            .GetCustomAttribute<HttpMethodAttribute>()!.Template);

    [Fact]
    public async Task Lists_the_categories_or_answers_not_found()
    {
        IReadOnlyList<AIPromptComplementCategoryDto> categories = [Category];
        _dispatcher.Handle = _ => categories;
        var category = Json(await _controller.List(Default, default))[0];
        Assert.Equal(2, category.GetProperty("orderRevision").GetInt64());
        Assert.Equal("OAB", category.GetProperty("complements")[0].GetProperty("title").GetString());

        _dispatcher.Handle = _ => null;
        AssertProblem(await _controller.List(null, default), 404, "ai_prompt.not_found");
    }

    [Fact]
    public async Task Creates_with_the_name_of_who_is_signed_in()
    {
        _dispatcher.Handle = _ => new AIPromptComplementResult(null, Detail);

        var created = Assert.IsType<CreatedResult>(await Create());

        Assert.Equal($"/api/ai/prompts/{Name}", created.Location);
        Assert.Equal("BarExam", Json(created).GetProperty("complement").GetProperty("category").GetString());
        Assert.Equal(new CreateAIPromptComplementCommand(Default, "BarExam", "OAB", "text", true, "ana@example.com"),
            Assert.Single(_dispatcher.Dispatched));
    }

    [Fact]
    public async Task Changes_a_complement()
    {
        _dispatcher.Handle = request => request is SaveAIPromptComplementCommand
            ? new SaveAIPromptResult(null, "TitleUpdated", Detail)
            : new AIPromptComplementResult(null, Detail);

        Assert.Equal("TitleUpdated", Json(await Save()).GetProperty("outcome").GetString());
        Assert.Equal(Name, Json(await SetActive()).GetProperty("name").GetString());
        Assert.Equal([new SaveAIPromptComplementCommand(Name, "OAB", "text", 3, "ana@example.com"), new SetAIPromptComplementActiveCommand(Name, false, 3)],
            _dispatcher.Dispatched);
    }

    [Fact]
    public async Task Deletes_without_a_body()
    {
        _dispatcher.Handle = _ => new DeleteAIPromptComplementResult(null);

        Assert.IsType<NoContentResult>(await Delete());
        Assert.Equal(new DeleteAIPromptComplementCommand(Name, 3), Assert.Single(_dispatcher.Dispatched));
    }

    [Fact]
    public async Task Reorders_and_previews()
    {
        _dispatcher.Handle = request => request is ReorderAIPromptComplementsCommand
            ? new ReorderAIPromptComplementsResult(null, Category)
            : new PreviewAIPromptResult(null, new AIPromptPreviewDto(true, "all", [new AssembledComplement(Name, "OAB", Hash)]));

        Assert.Equal("BarExam", Json(await Reorder()).GetProperty("category").GetString());
        var preview = Json(await Preview());
        Assert.Equal("all", preview.GetProperty("instructions").GetString());
        Assert.Equal(Hash, preview.GetProperty("complements")[0].GetProperty("hash").GetString());
    }

    [Theory]
    [InlineData(AIPromptErrors.NotFound, 404)]
    [InlineData(AIPromptErrors.Conflict, 409)]
    [InlineData(AIPromptComplementErrors.TitleTaken, 409)]
    [InlineData(AIPromptComplementErrors.AlreadyUsed, 409)]
    [InlineData(AIPromptComplementErrors.OrderConflict, 409)]
    public async Task Application_errors_have_a_status_and_a_code(string error, int status)
    {
        _dispatcher.Handle = request => request switch
        {
            SaveAIPromptComplementCommand => new SaveAIPromptResult(error, null, null),
            DeleteAIPromptComplementCommand => new DeleteAIPromptComplementResult(error),
            ReorderAIPromptComplementsCommand => new ReorderAIPromptComplementsResult(error, null),
            PreviewAIPromptQuery => new PreviewAIPromptResult(error, null),
            _ => AIPromptComplementResult.Fail(error)
        };

        foreach (var result in new[] { await Create(), await Save(), await SetActive(), await Delete(), await Reorder(), await Preview() })
            AssertProblem(result, status, error);
    }

    [Fact]
    public async Task Invalid_requests_are_answered_by_field()
    {
        _dispatcher.Handle = _ => throw new ValidationException([new ValidationFailure("title", "Complement title is required.")]);
        foreach (var result in new[] { await Create(), await Save(), await SetActive(), await Delete(), await Reorder(), await Preview() })
        {
            AssertProblem(result, 400, "validation.failed");
            Assert.True(Json(result).GetProperty("errors").TryGetProperty("title", out _));
        }

        _dispatcher.Dispatched.Clear();
        foreach (var result in new[] { await Save("Bad_Name"), await SetActive("Bad_Name"), await Delete("Bad_Name") })
            AssertProblem(result, 400, "validation.failed");
        Assert.Empty(_dispatcher.Dispatched);
    }
}

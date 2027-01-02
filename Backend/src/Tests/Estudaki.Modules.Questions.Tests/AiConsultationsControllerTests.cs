using System.Reflection;
using Estudaki.Api.Controllers.Backoffice;
using Estudaki.Commons.Core.AI.Consultations;
using Estudaki.Infrastructure.Crosscutting.Errors;
using Estudaki.Modules.Ai.Application.Usage;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using static Estudaki.Modules.Questions.Tests.QuestionReviewsControllerTests;

namespace Estudaki.Modules.Questions.Tests;

/// <summary>The usage endpoint (US4) lives in the API, tested here with the other API controllers.</summary>
public class AiConsultationsControllerTests
{
    private readonly FakeDispatcher _dispatcher = new();
    private readonly AiConsultationsController _controller;

    public AiConsultationsControllerTests()
    {
        _controller = new AiConsultationsController(_dispatcher);
        SignIn(_controller);
    }

    [Fact]
    public void Requires_the_backoffice_roles()
        => Assert.Equal("Admin,Backoffice", typeof(AiConsultationsController).GetCustomAttribute<AuthorizeAttribute>()?.Roles);

    [Fact]
    public async Task Passes_the_dates_and_filters_to_the_query()
    {
        var report = new AiUsageReport(1, 0, 10, 5, [], [], ["gpt-x"]);
        _dispatcher.Handle = _ => report;

        var result = await _controller.GetUsage("2026-12-01", "2026-12-31", "QuestionReview", "gpt-x", "publicNotice:n1", default);

        Assert.Same(report, Assert.IsType<OkObjectResult>(result).Value);
        var query = Assert.IsType<GetAiUsageQuery>(Assert.Single(_dispatcher.Dispatched));
        Assert.Equal(new DateOnly(2026, 12, 1), query.From);
        Assert.Equal(new DateOnly(2026, 12, 31), query.To);
        Assert.Equal(AiConsultationType.QuestionReview, query.Type);
        Assert.Equal("publicNotice:n1", query.Reference);
    }

    [Theory]
    [InlineData(null, "2026-12-31")]
    [InlineData("01/12/2026", "2026-12-31")]
    public async Task Invalid_period_answers_the_code(string? from, string? to)
    {
        _dispatcher.Handle = query => ((GetAiUsageQuery)query).From is null ? null : new AiUsageReport(0, 0, 0, 0, [], [], []);

        var result = await _controller.GetUsage(from, to, null, null, null, default);

        Assert.Equal(400, Assert.IsType<ApiErrorResult>(result).StatusCode);
        Assert.Equal("ai_usage.invalid_period", Code(result));
    }

    [Theory]
    [InlineData("questionreview")]
    [InlineData("0")]
    [InlineData("Other")]
    public async Task Unknown_type_is_a_validation_error(string type)
    {
        var result = await _controller.GetUsage("2026-12-01", "2026-12-02", type, null, null, default);

        Assert.Equal("validation.failed", Code(result));
        Assert.Empty(_dispatcher.Dispatched);
    }
}

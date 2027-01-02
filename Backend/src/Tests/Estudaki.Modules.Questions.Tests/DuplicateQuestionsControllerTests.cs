using System.Reflection;
using Estudaki.Api.Controllers.Backoffice;
using Estudaki.Infrastructure.Crosscutting.Errors;
using Estudaki.Modules.Questions.Application.Commands;
using Estudaki.Modules.Questions.Application.Duplicates;
using Estudaki.Modules.Questions.Application.Queries.CompareDuplicateQuestions;
using Estudaki.Modules.Questions.Application.Queries.GetDuplicateQuestionGroups;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using static Estudaki.Modules.Questions.Tests.QuestionReviewsControllerTests;

namespace Estudaki.Modules.Questions.Tests;

public class DuplicateQuestionsControllerTests
{
    private readonly FakeDispatcher _dispatcher = new();
    private readonly DuplicateQuestionsController _controller;

    public DuplicateQuestionsControllerTests()
    {
        _controller = new DuplicateQuestionsController(_dispatcher, _dispatcher);
        SignIn(_controller);
    }

    private static int? Status(IActionResult result) => Assert.IsType<ApiErrorResult>(result).StatusCode;

    [Fact]
    public void Requires_the_backoffice_roles()
        => Assert.Equal("Admin,Backoffice", typeof(DuplicateQuestionsController).GetCustomAttribute<AuthorizeAttribute>()!.Roles);

    [Fact]
    public async Task Returns_the_groups_at_90_by_default()
    {
        var expected = new DuplicateQuestionGroupsResult(90, 10, []);
        _dispatcher.Handle = _ => expected;

        var result = await _controller.GetGroups("n1");

        Assert.Same(expected, Assert.IsType<OkObjectResult>(result).Value);
        Assert.Equal(new GetDuplicateQuestionGroupsQuery("n1", 90), Assert.Single(_dispatcher.Dispatched));
    }

    [Fact]
    public async Task Unknown_notice_is_404()
    {
        var result = await _controller.GetGroups("n1", 75);

        Assert.Equal(404, Status(result));
        Assert.Equal("public_notice.not_found", Code(result));
    }

    [Fact]
    public async Task Invalid_level_is_left_to_the_exception_handler()
    {
        _dispatcher.Handle = _ => throw new ValidationException("invalid");

        await Assert.ThrowsAsync<ValidationException>(() => _controller.GetGroups("n1", 77));
    }

    [Fact]
    public async Task Compares_the_questions()
    {
        _dispatcher.Handle = _ => new CompareDuplicateQuestionsResult([], null, []);

        Assert.IsType<OkObjectResult>(await _controller.Compare("n1", new("q1", ["q1", "q2"])));
        var query = Assert.IsType<CompareDuplicateQuestionsQuery>(Assert.Single(_dispatcher.Dispatched));
        Assert.Equal(("n1", "q1"), (query.PublicNoticeId, query.ReferenceQuestionId));
    }

    [Fact]
    public async Task Comparison_errors_use_the_same_codes()
    {
        _dispatcher.Handle = _ => new CompareDuplicateQuestionsResult([], QuestionUnificationError.QuestionMissing, ["q2"]);

        Assert.Equal("question_unification.question_missing", Code(await _controller.Compare("n1", new("q1", ["q1", "q2"]))));
    }

    [Fact]
    public async Task Unifies_on_behalf_of_the_signed_in_user()
    {
        _dispatcher.Handle = _ => UnifyQuestionResult.Unified("q1", 3, 2);

        var result = await _controller.Unify("n1", new("q1", [new("q1", "h1"), new("q2", "h2")], ["q2"]));

        Assert.Equal(new UnifyQuestionsResponse("q1", 3, 2), Assert.IsType<OkObjectResult>(result).Value);
        var command = Assert.IsType<UnifyQuestionCommand>(Assert.Single(_dispatcher.Dispatched));
        Assert.Equal("user-42", command.RequestedBy);
        Assert.Equal([new QuestionToUnify("q1", "h1"), new QuestionToUnify("q2", "h2")], command.Questions);
        Assert.Equal(["q2"], command.ConfirmedPublishedQuestionIds);
    }

    [Theory]
    [InlineData(QuestionUnificationError.PublicNoticeNotFound, 404, "public_notice.not_found")]
    [InlineData(QuestionUnificationError.QuestionMissing, 409, "question_unification.question_missing")]
    [InlineData(QuestionUnificationError.NotInPublicNotice, 409, "question_unification.not_in_public_notice")]
    [InlineData(QuestionUnificationError.SameExam, 409, "question_unification.same_exam")]
    [InlineData(QuestionUnificationError.ContentChanged, 409, "question_unification.content_changed")]
    [InlineData(QuestionUnificationError.PublishedNotConfirmed, 409, "question_unification.published_not_confirmed")]
    [InlineData(QuestionUnificationError.Outdated, 409, "question_unification.outdated")]
    [InlineData(QuestionUnificationError.Incomplete, 500, "question_unification.incomplete")]
    public async Task Each_error_has_its_status_and_code(QuestionUnificationError error, int status, string code)
    {
        _dispatcher.Handle = _ => UnifyQuestionResult.Fail(error, ["q2"]);

        var result = await _controller.Unify("n1", new("q1", [new("q1", "h1"), new("q2", "h2")], null));

        Assert.Equal(status, Status(result));
        Assert.Equal(code, Code(result));
        Assert.Equal(["q2"], Assert.IsAssignableFrom<IEnumerable<string>>(
            Assert.IsType<ApiErrorResult>(result).Extensions!["questionIds"]));
    }

    [Fact]
    public async Task An_empty_body_reaches_the_validator_instead_of_failing()
    {
        _dispatcher.Handle = _ => throw new ValidationException("invalid");

        await Assert.ThrowsAsync<ValidationException>(() => _controller.Unify("n1", new(null, null, null)));
        await Assert.ThrowsAsync<ValidationException>(() => _controller.Compare("n1", new(null, null)));
    }
}

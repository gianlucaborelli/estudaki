using Estudaki.Modules.Questions.Application.Commands.CreateQuestionIssue;
using Estudaki.Modules.Questions.Tests.Fakes;

namespace Estudaki.Modules.Questions.Tests;

/// <summary>
/// Issue #18: a public issue report must only be accepted for published questions.
/// </summary>
public class CreateQuestionIssueCommandHandlerTests
{
    private readonly FakeQuestionRepository _questions = new();
    private readonly FakeQuestionIssueRepository _issues = new();
    private readonly CreateQuestionIssueCommandHandler _handler;

    public CreateQuestionIssueCommandHandlerTests()
    {
        _handler = new CreateQuestionIssueCommandHandler(
            _issues,
            _questions,
            new CreateQuestionIssueCommandValidator());
    }

    private static CreateQuestionIssueCommand BuildCommand(string questionId) => new()
    {
        QuestionId = questionId,
        UserName = "Student",
        UserEmail = "student@example.com",
        Type = "WrongAnswerKey",
        Description = "The answer key looks wrong."
    };

    [Fact]
    public async Task Accepts_issue_for_published_question()
    {
        var question = QuestionBuilder.Build(isPublished: true);
        _questions.Add(question);

        var result = await _handler.HandleAsync(BuildCommand(question.Id));

        Assert.True(result.Success);
        Assert.Single(_issues.Items);
    }

    // Issue #19 (B10): the e-mail was only validated by the Frontend.
    [Theory]
    [InlineData("not-an-email")]
    [InlineData("student@")]
    public async Task Rejects_issue_with_invalid_email(string email)
    {
        var question = QuestionBuilder.Build(isPublished: true);
        _questions.Add(question);
        var command = BuildCommand(question.Id);
        command.UserEmail = email;

        var result = await _handler.HandleAsync(command);

        Assert.False(result.Success);
        Assert.Empty(_issues.Items);
    }

    [Fact]
    public async Task Rejects_issue_for_unpublished_question()
    {
        var question = QuestionBuilder.Build(isPublished: false);
        _questions.Add(question);

        var result = await _handler.HandleAsync(BuildCommand(question.Id));

        Assert.Equal("question.not_found", result.Error?.Code);
        Assert.Empty(_issues.Items);
    }

    // Issue #3: the site allows a report without a description.
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public async Task Accepts_issue_without_description(string? description)
    {
        var question = QuestionBuilder.Build(isPublished: true);
        _questions.Add(question);

        Assert.True((await _handler.HandleAsync(BuildCommand(question.Id) with { Description = description })).Success);
    }

    [Fact]
    public async Task Rejects_a_description_over_the_limit()
    {
        var question = QuestionBuilder.Build(isPublished: true);
        _questions.Add(question);

        var result = await _handler.HandleAsync(BuildCommand(question.Id) with { Description = new string('a', 501) });

        Assert.Equal("A descrição deve ter no máximo 500 caracteres.", Assert.Single(result.ValidationResult.Errors).ErrorMessage);
        Assert.Null(result.Error);
    }
}

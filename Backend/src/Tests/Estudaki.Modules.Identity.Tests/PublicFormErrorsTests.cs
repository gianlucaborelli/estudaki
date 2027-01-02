using Estudaki.Modules.Identity.Application.Commands.Login;
using Estudaki.Modules.Identity.Application.Commands.Register;
using System.Net;
using System.Text.Json;
using Estudaki.Modules.Comunications.Application.Commands.CreateContactMessage;
using Estudaki.Modules.Questions.Application.Commands.CreateQuestionIssue;

namespace Estudaki.Modules.Identity.Tests;

/// <summary>Issue #3: the forms of the site, through the real controllers and validators.</summary>
public sealed class PublicFormErrorsTests : IDisposable
{
    private readonly ApiErrorHost _api = new();
    private CreateQuestionIssueCommand? _issue;

    public PublicFormErrorsTests() => _api.Dispatcher.Handle = async command => command switch
    {
        CreateContactMessageCommand contact => await new CreateContactMessageCommandHandler(
            null!, new CreateContactMessageCommandValidator()).HandleAsync(contact),
        CreateQuestionIssueCommand issue => Validate(issue),
        _ => throw new NotSupportedException()
    };

    public void Dispose() => _api.Dispose();

    private Estudaki.Commons.Core.CQRS.CommandResult Validate(CreateQuestionIssueCommand issue)
    {
        _issue = issue;
        return new IssueHandler().Validate(issue);
    }

    private sealed class IssueHandler : Estudaki.Commons.Core.CQRS.CommandHandler
    {
        public Estudaki.Commons.Core.CQRS.CommandResult Validate(CreateQuestionIssueCommand issue)
        {
            SetValidationResult(new CreateQuestionIssueCommandValidator().Validate(issue));
            return Result();
        }
    }

    [Fact]
    public async Task A_short_message_is_explained_in_its_field()
    {
        var (response, problem) = await _api.SendAsync(HttpMethod.Post, "/api/contacts",
            """{"name":"Ana","email":"ana@example.com","message":"Oi"}""");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("validation.failed", problem.GetProperty("code").GetString());
        var field = Assert.Single(problem.GetProperty("errors").EnumerateObject());
        Assert.Equal("message", field.Name);
        Assert.Equal("A mensagem deve ter pelo menos 10 caracteres.", field.Value[0].GetString());
    }

    [Fact]
    public async Task Missing_fields_get_the_messages_of_the_validator()
    {
        var (_, problem) = await _api.SendAsync(HttpMethod.Post, "/api/contacts", "{}");

        Assert.Equal("Informe seu nome.", problem.GetProperty("errors").GetProperty("name")[0].GetString());
        Assert.DoesNotContain("field is required", problem.GetRawText());
    }

    [Fact]
    public async Task The_question_of_an_issue_comes_from_the_route()
    {
        var (response, _) = await _api.SendAsync(HttpMethod.Post, "/api/questions/q1/issues",
            """{"userName":"Ana","userEmail":"ana@example.com","type":"Other"}""");

        Assert.True(response.IsSuccessStatusCode);
        Assert.Equal("q1", _issue?.QuestionId);
    }

    [Fact]
    public void An_empty_field_gets_only_one_message()
    {
        var failures = new LoginCommandValidator().Validate(new LoginCommand("", "")).Errors
            .Concat(new RegisterUserCommandValidator()
                .Validate(new RegisterUserCommand("", "", "", "")).Errors)
            .Concat(new CreateQuestionIssueCommandValidator().Validate(new CreateQuestionIssueCommand { UserEmail = "" }).Errors)
            .Select(failure => failure.ErrorMessage)
            .ToList();

        Assert.Equal(
            ["Informe o e-mail.", "Informe a senha.", "Informe o nome.", "Informe o e-mail.", "Informe a senha.",
                "Informe a questão.", "Informe seu nome.", "Informe seu e-mail.", "Selecione o tipo do problema."],
            failures);
    }

    [Theory]
    [InlineData("{")]
    [InlineData("")]
    public async Task An_unreadable_body_is_an_invalid_request(string body)
    {
        var (response, problem) = await _api.SendAsync(HttpMethod.Post, "/api/contacts", body);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("request.invalid", problem.GetProperty("code").GetString());
    }

    [Fact]
    public async Task A_value_of_the_wrong_type_does_not_show_the_framework_text()
    {
        var (response, problem) = await _api.SendAsync(HttpMethod.Get, "/api/questions?page=abc");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("Valor inválido.",
            Assert.Single(problem.GetProperty("errors").EnumerateObject()).Value[0].GetString());
    }
}

using Estudaki.Commons.Core.CQRS;
using Estudaki.Modules.Analytics.Application.Commands;
using Estudaki.Modules.Analytics.Domain.Enums;
using Estudaki.Modules.Questions.Application.DTOs;
using Estudaki.Modules.Questions.Application.Queries.GetQuestionById;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Estudaki.Api.Controllers;

[ApiController]
[Route("api/analytics")]
[AllowAnonymous]
public sealed class AnalyticsController(
    ICommandDispatcher commandDispatcher,
    IQueryDispatcher queryDispatcher,
    IHostEnvironment environment) : ControllerBase
{
    private const string VisitorCookie = "visitor_id";
    private const string SessionCookie = "session_id";

    [HttpPost("session")]
    public async Task<IActionResult> CreateOrRetrieveSession(CancellationToken cancellationToken)
    {
        var command = new CreateOrRetrieveVisitorSessionCommand
        {
            VisitorId = ReadGuidCookie(VisitorCookie),
            SessionId = ReadGuidCookie(SessionCookie)
        };
        var result = await commandDispatcher.DispatchAsync<CreateOrRetrieveVisitorSessionCommand, CommandResult>(
            command, cancellationToken);

        if (!result.Success)
            return BadRequest(result.ValidationResult.Errors);

        var session = (VisitorSessionResult)result.Data!;
        WriteCookie(VisitorCookie, session.VisitorId, TimeSpan.FromDays(365));
        WriteCookie(SessionCookie, session.SessionId, TimeSpan.FromMinutes(30));
        return Ok();
    }

    [HttpPost("questions/{questionId}/views")]
    public async Task<IActionResult> RegisterQuestionView(
        [FromRoute] string questionId,
        [FromBody] RegisterQuestionViewRequest request,
        CancellationToken cancellationToken)
    {
        var sessionId = ReadGuidCookie(SessionCookie);
        if (sessionId is null)
            return Unauthorized();

        if (!Enum.TryParse<QuestionViewContext>(request.Context, true, out var context) ||
            !Enum.IsDefined(context))
            return BadRequest("The view context is invalid.");

        var result = await commandDispatcher.DispatchAsync<RegisterQuestionViewCommand, CommandResult>(
            new RegisterQuestionViewCommand
            {
                SessionId = sessionId.Value,
                QuestionId = questionId,
                Context = context
            },
            cancellationToken);
        return result.Success ? Ok() : BadRequest(result.ValidationResult.Errors);
    }

    [HttpPost("questions/{questionId}/attempts")]
    public async Task<IActionResult> RegisterQuestionAttempt(
        [FromRoute] string questionId,
        [FromBody] RegisterQuestionAttemptRequest request,
        CancellationToken cancellationToken)
    {
        var sessionId = ReadGuidCookie(SessionCookie);
        if (sessionId is null)
            return Unauthorized();

        var question = await queryDispatcher.DispatchAsync<GetQuestionByIdQuery, QuestionDto?>(
            new GetQuestionByIdQuery(questionId), cancellationToken);
        if (question is null)
            return NotFound();

        if (question.Choices?.All(choice => !string.Equals(
                choice.Option, request.OptionSelected, StringComparison.Ordinal)) != false)
            return BadRequest("The selected option does not belong to the question.");

        var result = await commandDispatcher.DispatchAsync<RegisterQuestionAttemptCommand, CommandResult>(
            new RegisterQuestionAttemptCommand
            {
                SessionId = sessionId.Value,
                QuestionId = questionId,
                OptionSelected = request.OptionSelected
            },
            cancellationToken);
        return result.Success ? Ok() : BadRequest(result.ValidationResult.Errors);
    }

    private Guid? ReadGuidCookie(string name)
        => Guid.TryParse(Request.Cookies[name], out var value) ? value : null;

    private void WriteCookie(string name, Guid value, TimeSpan maxAge)
    {
        Response.Cookies.Append(name, value.ToString("D"), new CookieOptions
        {
            HttpOnly = true,
            Secure = !environment.IsDevelopment(),
            SameSite = SameSiteMode.Lax,
            Path = "/",
            MaxAge = maxAge
        });
    }
}

public sealed record RegisterQuestionAttemptRequest(string OptionSelected);

public sealed record RegisterQuestionViewRequest(string Context);

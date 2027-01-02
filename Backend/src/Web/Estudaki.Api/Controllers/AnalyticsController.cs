using Estudaki.Api.Security;
using Estudaki.Commons.Core.CQRS;
using Estudaki.Infrastructure.Crosscutting.Errors;
using Estudaki.Modules.Analytics.Application.Commands;
using Estudaki.Modules.Analytics.Application.Errors;
using Estudaki.Modules.Analytics.Domain.Enums;
using Estudaki.Modules.Questions.Application.Errors;
using Estudaki.Modules.Questions.Application.Queries.GetPublishedQuestionOptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using MongoDB.Bson;

namespace Estudaki.Api.Controllers;

/// <summary>
/// Eventos de analytics do site público. Os cookies visitor_id/session_id só existem para quem
/// consentiu com cookies de estatística; sem eles (ou com a sessão expirada) o evento é anônimo.
/// </summary>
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
    private static readonly TimeSpan VisitorLifetime = TimeSpan.FromDays(365);
    private static readonly TimeSpan SessionLifetime = TimeSpan.FromMinutes(30);

    [HttpPost("session")]
    [EnableRateLimiting(RateLimitPolicies.AnalyticsSession)]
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
            return this.Failure(result);

        var session = (VisitorSessionResult)result.Data!;
        WriteCookie(VisitorCookie, session.VisitorId, VisitorLifetime);
        WriteCookie(SessionCookie, session.SessionId, SessionLifetime);
        return Ok();
    }

    [HttpPost("questions/{questionId}/views")]
    [EnableRateLimiting(RateLimitPolicies.AnalyticsEvents)]
    public async Task<IActionResult> RegisterQuestionView(
        [FromRoute] string questionId,
        [FromBody] RegisterQuestionViewRequest request,
        CancellationToken cancellationToken)
    {
        if (!Enum.TryParse<QuestionViewContext>(request.Context, true, out var context) ||
            !Enum.IsDefined(context))
            return this.ValidationError("context", AnalyticsMessages.ViewContextInvalid);

        if (await GetPublishedOptionsAsync(questionId, cancellationToken) is null)
            return this.Error(QuestionErrors.QuestionNotFound);

        var sessionId = ReadGuidCookie(SessionCookie);
        var result = await commandDispatcher.DispatchAsync<RegisterQuestionViewCommand, CommandResult>(
            new RegisterQuestionViewCommand { SessionId = sessionId, QuestionId = questionId, Context = context },
            cancellationToken);
        return EventResponse(result, sessionId);
    }

    [HttpPost("questions/{questionId}/attempts")]
    [EnableRateLimiting(RateLimitPolicies.AnalyticsEvents)]
    public async Task<IActionResult> RegisterQuestionAttempt(
        [FromRoute] string questionId,
        [FromBody] RegisterQuestionAttemptRequest request,
        CancellationToken cancellationToken)
    {
        var options = await GetPublishedOptionsAsync(questionId, cancellationToken);
        if (options is null)
            return this.Error(QuestionErrors.QuestionNotFound);

        // Grava a alternativa como está na questão, para os relatórios casarem com o gabarito.
        var option = options.FirstOrDefault(item => string.Equals(
            item.Trim(), request.OptionSelected?.Trim(), StringComparison.OrdinalIgnoreCase));
        if (option is null)
            return this.ValidationError("optionSelected", AnalyticsMessages.OptionInvalid);

        var sessionId = ReadGuidCookie(SessionCookie);
        var result = await commandDispatcher.DispatchAsync<RegisterQuestionAttemptCommand, CommandResult>(
            new RegisterQuestionAttemptCommand { SessionId = sessionId, QuestionId = questionId, OptionSelected = option },
            cancellationToken);
        return EventResponse(result, sessionId);
    }

    private Task<IReadOnlyList<string>?> GetPublishedOptionsAsync(string questionId, CancellationToken cancellationToken)
        => ObjectId.TryParse(questionId, out _)
            ? queryDispatcher.DispatchAsync<GetPublishedQuestionOptionsQuery, IReadOnlyList<string>?>(
                new GetPublishedQuestionOptionsQuery(questionId), cancellationToken)
            : Task.FromResult<IReadOnlyList<string>?>(null);

    /// <summary>
    /// Renova o cookie de uma sessão ativa ou descarta o de uma sessão expirada, e diz ao cliente se
    /// o evento foi ligado a uma sessão: se não foi, quem consentiu cria uma sessão nova.
    /// </summary>
    private IActionResult EventResponse(CommandResult result, Guid? sessionId)
    {
        if (!result.Success)
            return this.Failure(result);

        var sessionActive = sessionId is not null && result.Data is EventResult { SessionActive: true };
        if (sessionId is { } id)
            WriteCookie(SessionCookie, sessionActive ? id : null, sessionActive ? SessionLifetime : TimeSpan.Zero);

        return Ok(new AnalyticsEventResponse(sessionActive));
    }

    private Guid? ReadGuidCookie(string name)
        => Guid.TryParse(Request.Cookies[name], out var value) ? value : null;

    private void WriteCookie(string name, Guid? value, TimeSpan maxAge)
    {
        Response.Cookies.Append(name, value?.ToString("D") ?? string.Empty, new CookieOptions
        {
            HttpOnly = true,
            Secure = !environment.IsDevelopment(),
            SameSite = SameSiteMode.Lax,
            Path = "/",
            MaxAge = maxAge
        });
    }
}

public sealed record RegisterQuestionAttemptRequest(string? OptionSelected);

public sealed record RegisterQuestionViewRequest(string Context);

/// <param name="SessionActive">O evento foi ligado a uma sessão ativa, que foi renovada.</param>
public sealed record AnalyticsEventResponse(bool SessionActive);

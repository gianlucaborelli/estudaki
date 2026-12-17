using System.Security.Claims;
using Estudaki.Api.Http;
using Estudaki.Api.Security;
using Estudaki.Commons.Core.CQRS;
using Estudaki.Modules.Identity.Application.Commands.Login;
using Estudaki.Modules.Identity.Application.Commands.Logout;
using Estudaki.Modules.Identity.Domain.Interfaces;
using FluentValidation.Results;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Estudaki.Api.Controllers;

[Route("api/[controller]")]
public class IdentityController(ICommandDispatcher commandDispatcher, IQueryDispatcher queryDispatcher, ILogger<IdentityController> logger) : ControllerBase
{
    private readonly ILogger<IdentityController> Logger = logger;
    public ICommandDispatcher CommandDispatcher = commandDispatcher;
    public IQueryDispatcher QueryDispatcher = queryDispatcher;

    [HttpPost("Login")]
    [EnableRateLimiting(RateLimitPolicies.Login)]
    public async Task<IActionResult> Login([FromBody] LoginCommand command)
    {
        var result = await CommandDispatcher.DispatchAsync<LoginCommand, CommandResult>(command);
        if (result.Success)
            return Ok(result.Data);

        var errors = result.ValidationResult.Errors;
        var authCode = errors.Select(error => error.ErrorCode).FirstOrDefault(code => code?.StartsWith("auth.") == true);

        return authCode switch
        {
            AuthErrorCodes.LockedOut =>
                ApiProblem.Result(HttpContext, StatusCodes.Status423Locked, authCode, "Account temporarily locked."),
            AuthErrorCodes.EmailNotConfirmed =>
                ApiProblem.Result(HttpContext, StatusCodes.Status403Forbidden, authCode, "E-mail not confirmed."),
            not null =>
                ApiProblem.Result(HttpContext, StatusCodes.Status401Unauthorized, AuthErrorCodes.InvalidCredentials, "Invalid credentials."),
            null => LoginValidationProblem(errors)
        };
    }

    [HttpPost("Logout")]
    [AllowAnonymous]
    public async Task<IActionResult> Logout()
    {
        await CommandDispatcher.DispatchAsync<LogoutCommand, CommandResult>(new LogoutCommand());
        return NoContent();
    }

    [Authorize]
    [HttpGet("Me")]
    public IActionResult Me()
    {
        Logger.LogInformation("User {UserId} is authenticated", User.FindFirstValue(ClaimTypes.NameIdentifier));
        return Ok(new
        {
            IsAuthenticated = true,
            UserId = User.FindFirstValue(ClaimTypes.NameIdentifier),
            Roles = User.FindAll(ClaimTypes.Role).Select(claim => claim.Value).ToArray()
        });
    }

    private ObjectResult LoginValidationProblem(IEnumerable<ValidationFailure> errors)
    {
        var problem = ApiProblem.Create(HttpContext, StatusCodes.Status400BadRequest, "validation.failed", "Invalid request.");
        problem.Extensions["errors"] = errors
            .GroupBy(error => error.PropertyName)
            .ToDictionary(group => group.Key, group => group.Select(error => error.ErrorMessage).ToArray());

        return new ObjectResult(problem)
        {
            StatusCode = StatusCodes.Status400BadRequest,
            ContentTypes = { ApiProblem.ContentType }
        };
    }
}

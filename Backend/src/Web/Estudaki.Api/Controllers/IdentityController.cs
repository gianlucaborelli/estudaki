using System.Security.Claims;
using Estudaki.Api.Security;
using Estudaki.Commons.Core.CQRS;
using Estudaki.Infrastructure.Crosscutting.Errors;
using Estudaki.Modules.Identity.Application.Commands.Login;
using Estudaki.Modules.Identity.Application.Commands.Logout;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Estudaki.Api.Controllers;

[ApiController]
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
        return result.Success ? Ok(result.Data) : this.Failure(result);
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
}

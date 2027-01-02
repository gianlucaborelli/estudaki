using Estudaki.Commons.Core.CQRS;
using Estudaki.Modules.Comunications.Application.Commands.CreateContactMessage;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Estudaki.Api.Security;
using Estudaki.Infrastructure.Crosscutting.Errors;

namespace Estudaki.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ContactsController : ControllerBase
{
    private readonly ICommandDispatcher _commandDispatcher;

    public ContactsController(ICommandDispatcher commandDispatcher)
    {
        _commandDispatcher = commandDispatcher;
    }

    [HttpPost]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicies.PublicWrite)]
    public async Task<IActionResult> CreateContact([FromBody] CreateContactMessageCommand command)
    {
        var result = await _commandDispatcher.DispatchAsync<CreateContactMessageCommand, CommandResult>(command);

        return result.Success ? Ok() : this.Failure(result);
    }
}

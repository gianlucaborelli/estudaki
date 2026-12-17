using Estudaki.Commons.Core.CQRS;
using Estudaki.Modules.Identity.Domain.Interfaces;

namespace Estudaki.Modules.Identity.Application.Commands.Logout;

public class LogoutCommandHandler(IAuthenticationService authenticationService)
    : CommandHandler, ICommandHandler<LogoutCommand, CommandResult>
{
    public async Task<CommandResult> HandleAsync(LogoutCommand command, CancellationToken cancellationToken = default)
    {
        await authenticationService.LogoutAsync(cancellationToken);
        return Result();
    }
}

using Estudaki.Commons.Core.CQRS;
using Estudaki.Modules.Identity.Application.Errors;
using Estudaki.Modules.Identity.Domain.Interfaces;

namespace Estudaki.Modules.Identity.Application.Commands.Register;

public class RegisterUserCommandHandler : CommandHandler, ICommandHandler<RegisterUserCommand, CommandResult>
{
    private readonly IAuthenticationService _authenticationService;

    public RegisterUserCommandHandler(IAuthenticationService authenticationService)
    {
        _authenticationService = authenticationService ?? throw new ArgumentNullException(nameof(authenticationService));
    }

    public async Task<CommandResult> HandleAsync(RegisterUserCommand command, CancellationToken cancellationToken = default)
    {
        var result = await _authenticationService.Register(command.Name, command.Email, command.Password, cancellationToken);

        if (result.Success)
            return Result();

        AddError(AuthErrors.RegistrationFailed);

        return Result();
    }
}

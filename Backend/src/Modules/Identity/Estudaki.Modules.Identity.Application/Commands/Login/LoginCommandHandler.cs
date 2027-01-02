using Estudaki.Commons.Core.CQRS;
using Estudaki.Modules.Identity.Application.Commands.Login;
using Estudaki.Modules.Identity.Application.Errors;
using Estudaki.Modules.Identity.Domain.Interfaces;
using FluentValidation;

namespace Estudaki.Modules.Identity.Application.Commands;

/// <summary>
/// Handler para o comando de login.
/// </summary>
public class LoginCommandHandler : CommandHandler, ICommandHandler<LoginCommand, CommandResult>
{
    private readonly IAuthenticationService _authenticationService;
    private readonly IValidator<LoginCommand> _validator;

    public LoginCommandHandler(IAuthenticationService authenticationService, IValidator<LoginCommand> validator)
    {
        _authenticationService = authenticationService ?? throw new ArgumentNullException(nameof(authenticationService));
        _validator = validator ?? throw new ArgumentNullException(nameof(validator));
    }

    public async Task<CommandResult> HandleAsync(LoginCommand command, CancellationToken cancellationToken = default)
    {
        if (command == null)
            throw new ArgumentNullException(nameof(command));

        SetValidationResult(await _validator.ValidateAsync(command, cancellationToken));
        if (!CommandResult.Success) return Result();

        var result = await _authenticationService.LoginAsync(command.Email, command.Password, cancellationToken);

        if (!result.Success)
        {
            // The service answers the code; an unknown one is not revealed.
            AddError(AuthErrorCatalog.Instance.Find(result.Message) ?? AuthErrors.InvalidCredentials);
            return Result();
        }

        return Result(new LoginCommandResult(
            result.Data.UserId,
            result.Data.Email,
            result.Data.Name,
            result.Data.Roles)
        );
    }
}

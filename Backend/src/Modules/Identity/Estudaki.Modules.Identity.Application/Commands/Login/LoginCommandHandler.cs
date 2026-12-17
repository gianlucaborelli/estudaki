using Estudaki.Commons.Core.CQRS;
using Estudaki.Modules.Identity.Application.Commands.Login;
using Estudaki.Modules.Identity.Domain.Interfaces;
using FluentValidation;
using FluentValidation.Results;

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
            // The failure code travels in ErrorCode so the API can map it to the right status.
            CommandResult.ValidationResult.Errors.Add(
                new ValidationFailure(string.Empty, "Authentication failed.") { ErrorCode = result.Message });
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

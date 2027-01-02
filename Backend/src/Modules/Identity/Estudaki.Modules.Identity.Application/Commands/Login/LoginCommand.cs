using Estudaki.Commons.Core.CQRS;
using Estudaki.Commons.Core.Errors;
using Estudaki.Modules.Identity.Application.Errors;
using FluentValidation;

namespace Estudaki.Modules.Identity.Application.Commands.Login;

/// <summary>
/// Command para autenticar um usuário com email e senha.
/// </summary>
public record LoginCommand(string Email, string Password) : ICommand<CommandResult>;

public record LoginCommandResult(
    string UserId,
    string Email,
    string Name,
    List<string> Roles
);
public class LoginCommandValidator : AbstractValidator<LoginCommand>
{
    internal const int MinimumPasswordLength = 6;

    public LoginCommandValidator()
    {
        // An empty field gets only one message.
        RuleLevelCascadeMode = CascadeMode.Stop;

        RuleFor(x => x.Email)
            .NotEmpty()
            .WithLocalizedMessage(AuthMessages.EmailRequired)
            .EmailAddress()
            .WithLocalizedMessage(AuthMessages.EmailInvalid);

        RuleFor(x => x.Password)
            .NotEmpty()
            .WithLocalizedMessage(AuthMessages.PasswordRequired)
            .MinimumLength(MinimumPasswordLength)
            .WithLocalizedMessage(AuthMessages.PasswordTooShort, MinimumPasswordLength);
    }
}

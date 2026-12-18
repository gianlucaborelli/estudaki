using Estudaki.Commons.Core.CQRS;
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
    public LoginCommandValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty()
            .WithMessage("Email is required.")
            .EmailAddress()
            .WithMessage("Email is invalid.");

        RuleFor(x => x.Password)
            .NotEmpty()
            .WithMessage("Password is required.")
            .MinimumLength(6)
            .WithMessage("Password must be at least 6 characters long.");
    }
}

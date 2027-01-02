using Estudaki.Commons.Core.CQRS;
using Estudaki.Commons.Core.Errors;
using Estudaki.Modules.Identity.Application.Commands.Login;
using Estudaki.Modules.Identity.Application.Errors;
using FluentValidation;
using FluentValidation.Results;

namespace Estudaki.Modules.Identity.Application.Commands.Register;

public record RegisterUserCommand(string Name, string Email, string Password, string ConfirmPassword) : ICommand<CommandResult>;

public class RegisterUserCommandValidator : AbstractValidator<RegisterUserCommand>
{
    private const int MinimumNameLength = 2;

    public RegisterUserCommandValidator()
    {
        // An empty field gets only one message.
        RuleLevelCascadeMode = CascadeMode.Stop;

        RuleFor(x => x.Name)
            .NotEmpty()
            .WithLocalizedMessage(AuthMessages.NameRequired)
            .MinimumLength(MinimumNameLength)
            .WithLocalizedMessage(AuthMessages.NameTooShort, MinimumNameLength);
        RuleFor(x => x.Email)
            .NotEmpty()
            .WithLocalizedMessage(AuthMessages.EmailRequired)
            .EmailAddress()
            .WithLocalizedMessage(AuthMessages.EmailInvalid);
        RuleFor(x => x.Password)
            .NotEmpty()
            .WithLocalizedMessage(AuthMessages.PasswordRequired)
            .MinimumLength(LoginCommandValidator.MinimumPasswordLength)
            .WithLocalizedMessage(AuthMessages.PasswordTooShort, LoginCommandValidator.MinimumPasswordLength);
        RuleFor(x => x.ConfirmPassword)
            .Equal(x => x.Password)
            .WithLocalizedMessage(AuthMessages.PasswordsDoNotMatch);
    }
}

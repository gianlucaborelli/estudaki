using Estudaki.Commons.Core.CQRS;
using FluentValidation;

namespace Estudaki.Modules.Comunications.Application.Commands.CreateContactMessage
{
    public record CreateContactMessageCommand
    (
        string Name, 
        string Email, 
        string Message, 
        bool CanBeReplied, 
        string? UserId
    ) : ICommand<CommandResult>;

    public class CreateContactMessageCommandValidator : AbstractValidator<CreateContactMessageCommand>
    {
        public CreateContactMessageCommandValidator()
        {
            RuleFor(x => x.Name).NotEmpty()
                .WithMessage("Name is required.");
            RuleFor(x => x.Email).EmailAddress()
                .WithMessage("Email must be valid.");
            RuleFor(x => x.Message).MinimumLength(10)
                .WithMessage("Message must be at least 10 characters long.");
        }
    }
}

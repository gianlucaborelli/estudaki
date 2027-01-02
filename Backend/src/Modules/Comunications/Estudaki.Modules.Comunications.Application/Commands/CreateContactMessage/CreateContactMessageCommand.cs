using Estudaki.Commons.Core.CQRS;
using Estudaki.Commons.Core.Errors;
using Estudaki.Modules.Comunications.Application.Errors;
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
        private const int MinimumMessageLength = 10;

        public CreateContactMessageCommandValidator()
        {
            RuleFor(x => x.Name).NotEmpty()
                .WithLocalizedMessage(ContactMessages.NameRequired);
            RuleFor(x => x.Email).EmailAddress()
                .WithLocalizedMessage(ContactMessages.EmailInvalid);
            RuleFor(x => x.Message).MinimumLength(MinimumMessageLength)
                .WithLocalizedMessage(ContactMessages.MessageTooShort, MinimumMessageLength);
        }
    }
}

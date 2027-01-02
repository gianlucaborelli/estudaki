using Estudaki.Commons.Core.CQRS;
using Estudaki.Commons.Core.Errors;
using Estudaki.Modules.Questions.Application.Errors;
using Estudaki.Modules.Questions.Domain.ValueObjects;
using FluentValidation;
using FluentValidation.Results;

namespace Estudaki.Modules.Questions.Application.Commands;

public record UpdateAreaCommand(string Id, string Name, AreaType Type) : ICommand<CommandResult>;

public class UpdateAreaCommandValidator : AbstractValidator<UpdateAreaCommand>
{
    public UpdateAreaCommandValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty()
            .WithLocalizedMessage(QuestionMessages.AreaRequired);

        RuleFor(x => x.Name)
            .NotEmpty()
            .WithLocalizedMessage(QuestionMessages.AreaNameRequired)
            .MaximumLength(CreateAreaCommandValidator.MaximumNameLength)
            .WithLocalizedMessage(QuestionMessages.AreaNameTooLong, CreateAreaCommandValidator.MaximumNameLength);

        RuleFor(x => x.Type)
            .IsInEnum()
            .WithLocalizedMessage(QuestionMessages.AreaTypeInvalid);
    }
}

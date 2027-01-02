using System;
using System.Collections.Generic;
using System.Text;
using Estudaki.Commons.Core.CQRS;
using Estudaki.Commons.Core.Errors;
using Estudaki.Modules.Questions.Application.Errors;
using Estudaki.Modules.Questions.Domain.ValueObjects;
using FluentValidation;

namespace Estudaki.Modules.Questions.Application.Commands.CreateQuestionIssue;

public record CreateQuestionIssueCommand : ICommand<CommandResult>
{    
    public string QuestionId { get; set; } = default!;
    public string UserName { get; set; } = default!;
    public string UserEmail { get; set; } = default!;
    public bool CanBeReplied { get; set; } = false;
    public string Type { get; set; } = default!;
    public string? Description { get; set; }
}

public class CreateQuestionIssueCommandValidator : AbstractValidator<CreateQuestionIssueCommand>
{
    private const int MaximumDescriptionLength = 500;

    public CreateQuestionIssueCommandValidator()
    {
        // An empty field gets only one message.
        RuleLevelCascadeMode = CascadeMode.Stop;

        RuleFor(x => x.QuestionId).NotEmpty()
            .WithLocalizedMessage(QuestionMessages.QuestionRequired);
        RuleFor(x => x.UserName).NotEmpty()
            .WithLocalizedMessage(QuestionMessages.NameRequired);
        RuleFor(x => x.UserEmail).NotEmpty()
            .WithLocalizedMessage(QuestionMessages.EmailRequired)
            .EmailAddress()
            .WithLocalizedMessage(QuestionMessages.EmailInvalid);
        RuleFor(x => x.Type).NotEmpty()
            .WithLocalizedMessage(QuestionMessages.IssueTypeRequired);
        RuleFor(x => x.Description).MaximumLength(MaximumDescriptionLength)
            .WithLocalizedMessage(QuestionMessages.IssueDescriptionTooLong, MaximumDescriptionLength);
    }
}

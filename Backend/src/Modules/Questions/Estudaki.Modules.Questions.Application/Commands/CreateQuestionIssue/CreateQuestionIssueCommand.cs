using System;
using System.Collections.Generic;
using System.Text;
using Estudaki.Commons.Core.CQRS;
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
    public CreateQuestionIssueCommandValidator()
    {
        RuleFor(x => x.QuestionId).NotEmpty()
            .WithMessage("Question ID is required.");
        RuleFor(x => x.UserName).NotEmpty()
            .WithMessage("User name is required.");
        RuleFor(x => x.UserEmail).NotEmpty()
            .WithMessage("User email is required.")
            .EmailAddress()
            .WithMessage("User email is invalid.");
        RuleFor(x => x.Type).NotEmpty()
            .WithMessage("Question type is required.");
        RuleFor(x => x.Description).NotEmpty()
            .WithMessage("Question description is required.");
    }
}

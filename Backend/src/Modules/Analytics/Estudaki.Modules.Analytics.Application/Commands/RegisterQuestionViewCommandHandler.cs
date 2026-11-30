using Estudaki.Commons.Core.CQRS;
using Estudaki.Modules.Analytics.Domain.Repositories;
using FluentValidation.Results;

namespace Estudaki.Modules.Analytics.Application.Commands;

public sealed class RegisterQuestionViewCommandHandler(IAnalyticsRepository repository)
    : CommandHandler, ICommandHandler<RegisterQuestionViewCommand, CommandResult>
{
    public async Task<CommandResult> HandleAsync(
        RegisterQuestionViewCommand command,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(command.QuestionId))
            return Invalid("QuestionId is required.");

        var registered = await repository.RegisterQuestionViewAsync(
            command.SessionId, command.QuestionId.Trim(), command.Context, cancellationToken);
        return registered ? Result() : Invalid("Session is missing or expired.");
    }

    private static CommandResult Invalid(string message)
    {
        var result = new CommandResult();
        result.ValidationResult.Errors.Add(new ValidationFailure(string.Empty, message));
        return result;
    }
}

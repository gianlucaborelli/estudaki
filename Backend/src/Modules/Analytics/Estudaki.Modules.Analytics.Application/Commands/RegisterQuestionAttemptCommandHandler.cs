using Estudaki.Commons.Core.CQRS;
using Estudaki.Modules.Analytics.Domain.Repositories;
using FluentValidation.Results;

namespace Estudaki.Modules.Analytics.Application.Commands;

public sealed class RegisterQuestionAttemptCommandHandler(IAnalyticsRepository repository)
    : CommandHandler, ICommandHandler<RegisterQuestionAttemptCommand, CommandResult>
{
    public async Task<CommandResult> HandleAsync(
        RegisterQuestionAttemptCommand command,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(command.QuestionId) ||
            string.IsNullOrWhiteSpace(command.OptionSelected))
            return Invalid("QuestionId and OptionSelected are required.");

        var registered = await repository.RegisterQuestionAttemptAsync(
            command.SessionId,
            command.QuestionId.Trim(),
            command.OptionSelected.Trim(),
            cancellationToken);
        return registered ? Result() : Invalid("Session is missing or expired.");
    }

    private static CommandResult Invalid(string message)
    {
        var result = new CommandResult();
        result.ValidationResult.Errors.Add(new ValidationFailure(string.Empty, message));
        return result;
    }
}

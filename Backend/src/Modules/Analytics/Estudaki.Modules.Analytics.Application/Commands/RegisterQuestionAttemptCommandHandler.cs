using Estudaki.Commons.Core.CQRS;
using Estudaki.Modules.Analytics.Application.Errors;
using Estudaki.Modules.Analytics.Domain.Repositories;

namespace Estudaki.Modules.Analytics.Application.Commands;

public sealed class RegisterQuestionAttemptCommandHandler(IAnalyticsRepository repository)
    : CommandHandler, ICommandHandler<RegisterQuestionAttemptCommand, CommandResult>
{
    public async Task<CommandResult> HandleAsync(
        RegisterQuestionAttemptCommand command,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(command.QuestionId))
            AddValidationError(nameof(command.QuestionId), AnalyticsMessages.QuestionRequired);
        if (string.IsNullOrWhiteSpace(command.OptionSelected))
            AddValidationError(nameof(command.OptionSelected), AnalyticsMessages.OptionInvalid);
        if (!CommandResult.Success)
            return Result();

        var sessionId = await RegisterQuestionViewCommandHandler.ActiveSessionAsync(
            repository, command.SessionId, cancellationToken);
        await repository.RegisterQuestionAttemptAsync(
            sessionId, command.QuestionId.Trim(), command.OptionSelected.Trim(), cancellationToken);
        return Result(new EventResult(sessionId.HasValue));
    }
}

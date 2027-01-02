using Estudaki.Commons.Core.CQRS;
using Estudaki.Modules.Analytics.Application.Errors;
using Estudaki.Modules.Analytics.Domain.Repositories;

namespace Estudaki.Modules.Analytics.Application.Commands;

public sealed class RegisterQuestionViewCommandHandler(IAnalyticsRepository repository)
    : CommandHandler, ICommandHandler<RegisterQuestionViewCommand, CommandResult>
{
    public async Task<CommandResult> HandleAsync(
        RegisterQuestionViewCommand command,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(command.QuestionId))
        {
            AddValidationError(nameof(command.QuestionId), AnalyticsMessages.QuestionRequired);
            return Result();
        }

        var sessionId = await ActiveSessionAsync(repository, command.SessionId, cancellationToken);
        await repository.RegisterQuestionViewAsync(
            sessionId, command.QuestionId.Trim(), command.Context, cancellationToken);
        return Result(new EventResult(sessionId.HasValue));
    }

    internal static async Task<Guid?> ActiveSessionAsync(
        IAnalyticsRepository repository, Guid? sessionId, CancellationToken cancellationToken)
        => sessionId is { } id && await repository.TouchSessionAsync(id, cancellationToken) ? id : null;
}

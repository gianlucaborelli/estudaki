using Estudaki.Commons.Core.CQRS;
using Estudaki.Modules.Analytics.Domain.Repositories;

namespace Estudaki.Modules.Analytics.Application.Commands;

public sealed class CreateOrRetrieveVisitorSessionCommandHandler(IAnalyticsRepository repository)
    : CommandHandler, ICommandHandler<CreateOrRetrieveVisitorSessionCommand, CommandResult>
{
    public async Task<CommandResult> HandleAsync(
        CreateOrRetrieveVisitorSessionCommand command,
        CancellationToken cancellationToken = default)
    {
        var visitorId = command.VisitorId ?? Guid.NewGuid();
        var session = await repository.CreateOrRetrieveVisitorSessionAsync(
            visitorId, command.SessionId, cancellationToken);

        return Result(new VisitorSessionResult(session.VisitorId, session.SessionId));
    }
}

using Estudaki.Commons.Core.CQRS;

namespace Estudaki.Modules.Analytics.Application.Commands;

public sealed class CreateOrRetrieveVisitorSessionCommand : ICommand<CommandResult>
{
    public Guid? VisitorId { get; init; }
    public Guid? SessionId { get; init; }
}

public sealed record VisitorSessionResult(Guid VisitorId, Guid SessionId);

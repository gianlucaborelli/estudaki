using Estudaki.Commons.Core.CQRS;
using Estudaki.Modules.Analytics.Domain.Enums;

namespace Estudaki.Modules.Analytics.Application.Commands;

public sealed class RegisterQuestionViewCommand : ICommand<CommandResult>
{
    /// <summary>Sessão do cookie, se houver; sem sessão ativa o evento é anônimo.</summary>
    public Guid? SessionId { get; init; }
    public string QuestionId { get; init; } = string.Empty;
    public QuestionViewContext Context { get; init; }
}

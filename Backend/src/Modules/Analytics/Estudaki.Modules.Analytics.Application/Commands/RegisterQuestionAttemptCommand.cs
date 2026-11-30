using Estudaki.Commons.Core.CQRS;

namespace Estudaki.Modules.Analytics.Application.Commands;

public sealed class RegisterQuestionAttemptCommand : ICommand<CommandResult>
{
    public Guid SessionId { get; init; }
    public string QuestionId { get; init; } = string.Empty;
    public string OptionSelected { get; init; } = string.Empty;
}

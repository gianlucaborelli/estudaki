using Estudaki.Commons.Core.CQRS;

namespace Estudaki.Modules.Questions.Application.Commands;

public record RegisterIndexNowResultCommand(IReadOnlyList<string> QuestionIds, bool Submitted, int? HttpStatus) : ICommand;

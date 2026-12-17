using Estudaki.Commons.Core.CQRS;

namespace Estudaki.Modules.Questions.Application.Commands;

public record PublishQuestionCommand(string QuestionId) : ICommand;

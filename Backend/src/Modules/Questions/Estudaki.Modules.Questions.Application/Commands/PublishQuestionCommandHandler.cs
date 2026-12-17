using Estudaki.Commons.Core.CQRS;
using Estudaki.Modules.Questions.Domain.Repositories;

namespace Estudaki.Modules.Questions.Application.Commands;

public class PublishQuestionCommandHandler(IQuestionRepository questions) : ICommandHandler<PublishQuestionCommand>
{
    public Task HandleAsync(PublishQuestionCommand command, CancellationToken cancellationToken = default)
        => questions.MarkPublishedAsync(command.QuestionId, cancellationToken);
}

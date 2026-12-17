using Estudaki.Commons.Core.CQRS;
using Estudaki.Modules.Questions.Domain.Repositories;
using Estudaki.Modules.Questions.Domain.ValueObjects;

namespace Estudaki.Modules.Questions.Application.Commands;

public class RegisterIndexNowResultCommandHandler(IQuestionRepository questions)
    : ICommandHandler<RegisterIndexNowResultCommand>
{
    public Task HandleAsync(RegisterIndexNowResultCommand command, CancellationToken cancellationToken = default)
        => questions.SetIndexNowResultAsync(
            command.QuestionIds,
            command.Submitted ? IndexNowStatus.Submitted : IndexNowStatus.Failed,
            command.HttpStatus,
            cancellationToken);
}

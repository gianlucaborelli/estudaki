using Estudaki.Modules.Questions.Domain.Events;

namespace Estudaki.Modules.Questions.Application.Commands;

public interface IPublicationEventPublisher
{
    Task PublishAsync(QuestionPublicationRequested publication, CancellationToken cancellationToken);
}

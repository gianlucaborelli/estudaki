using Estudaki.Infrastructure.Messaging.MessageBus;
using Estudaki.Modules.Questions.Application.Commands;
using Estudaki.Modules.Questions.Domain.Events;

namespace Estudaki.Modules.Questions.WorkerService;

public class PublicationEventPublisher(IMessageBus bus) : IPublicationEventPublisher
{
    public Task RequestIndexNowAsync(IReadOnlyList<string> questionIds, CancellationToken cancellationToken)
        => bus.PublishAsync(new QuestionsIndexNowRequested { QuestionIds = [.. questionIds] }, cancellationToken);
}

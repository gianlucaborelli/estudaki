using Estudaki.Commons.Core.AI.Consultations;
using Estudaki.Infrastructure.Messaging.MessageBus;
using Estudaki.Modules.Ai.Application.Interfaces;

namespace Estudaki.Modules.Ai.WorkerService;

public sealed class AiConsultationEventPublisher(IMessageBus bus) : IAiConsultationEventPublisher
{
    public Task PublishCompletedAsync(AiConsultationCompleted completed, CancellationToken cancellationToken = default)
        => bus.PublishAsync(completed, cancellationToken);
}

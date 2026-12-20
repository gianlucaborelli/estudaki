using Estudaki.Commons.Core.AI.Consultations;
using Estudaki.Infrastructure.Messaging.MessageBus;
using Estudaki.Modules.Questions.Application.Reviews;

namespace Estudaki.Modules.Questions.WorkerService;

public sealed class AiConsultationRequester(IMessageBus bus) : IAiConsultationRequester
{
    public Task RequestAsync(AiConsultationRequested request, CancellationToken cancellationToken = default)
        => bus.PublishAsync(request, cancellationToken);
}

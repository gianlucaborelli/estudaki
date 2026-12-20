using Estudaki.Commons.Core.AI.Consultations;

namespace Estudaki.Modules.Ai.Application.Interfaces;

/// <summary>Publishes the end of a consultation back to the caller (over the message bus).</summary>
public interface IAiConsultationEventPublisher
{
    Task PublishCompletedAsync(AiConsultationCompleted completed, CancellationToken cancellationToken = default);
}

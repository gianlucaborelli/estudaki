using Estudaki.Commons.Core.AI.Consultations;

namespace Estudaki.Modules.Questions.Application.Reviews;

/// <summary>Sends a consultation request to the AI module (over the message bus).</summary>
public interface IAiConsultationRequester
{
    /// <summary>Throws when the request could not be published.</summary>
    Task RequestAsync(AiConsultationRequested request, CancellationToken cancellationToken = default);
}

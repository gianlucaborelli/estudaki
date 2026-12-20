using Estudaki.Commons.Core.AI.Consultations;
using Estudaki.Commons.Core.CQRS;

namespace Estudaki.Modules.Questions.Application.Commands.Reviews.CompleteQuestionReview;

/// <summary>Applies the end of an AI consultation (<see cref="AiConsultationCompleted"/>) to its review.</summary>
public sealed record CompleteQuestionReviewCommand(
    Guid ConsultationId,
    AiConsultationType Type,
    AiConsultationOutcome Status,
    string? Error) : ICommand
{
    public static CompleteQuestionReviewCommand From(AiConsultationCompleted completed)
        => new(completed.ConsultationId, completed.Type, completed.Status, completed.Error);
}

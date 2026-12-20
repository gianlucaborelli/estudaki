using Estudaki.Commons.Core.AI.Consultations;
using Estudaki.Commons.Core.AI.Consultations.QuestionReview;
using Estudaki.Commons.Storage.Json;
using Estudaki.Modules.Questions.Domain.Entities;

namespace Estudaki.Modules.Questions.Application.Reviews;

/// <summary>Reads the consultation record of a review from the bucket (written by the AI module).</summary>
public sealed class QuestionReviewRecordReader(IJsonStorage storage)
{
    /// <summary>The record, or null when it could not be read.</summary>
    public async Task<AiConsultationRecord<ReviewQuestionInput, QuestionReview>?> ReadAsync(
        QuestionReviewRequest review,
        CancellationToken cancellationToken = default)
    {
        var result = await storage.GetJsonAsync<AiConsultationRecord<ReviewQuestionInput, QuestionReview>>(
            AiConsultationStorage.Schema,
            AiConsultationStorage.TypeName(review.Type),
            AiConsultationStorage.Id(review.Id),
            cancellationToken: cancellationToken);

        return result.Success && result.Data?.Input is not null ? result.Data : null;
    }
}

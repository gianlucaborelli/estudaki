using Estudaki.Commons.Core.AI.Consultations;
using Estudaki.Commons.Core.CQRS;
using Estudaki.Modules.Questions.Application.Reviews;
using Estudaki.Modules.Questions.Domain.Entities;
using Estudaki.Modules.Questions.Domain.Repositories;
using Estudaki.Modules.Questions.Domain.Reviews;
using Microsoft.Extensions.Logging;

namespace Estudaki.Modules.Questions.Application.Commands.Reviews.CompleteQuestionReview;

/// <summary>
/// Idempotent consumer of the AI completions (FR-011): only a pending review changes. With
/// suggestions it awaits a decision, without any it is decided, and a failed consultation fails it.
/// A repeated notice, another consultation type or a review already expired is ignored. An
/// unreadable record throws, so the message goes to the error queue and can be reprocessed.
/// </summary>
public sealed class CompleteQuestionReviewCommandHandler(
    IQuestionReviewRepository reviews,
    QuestionReviewRecordReader records,
    QuestionReviewProgressService progress,
    ILogger<CompleteQuestionReviewCommandHandler> logger) : ICommandHandler<CompleteQuestionReviewCommand>
{
    public async Task HandleAsync(CompleteQuestionReviewCommand command, CancellationToken cancellationToken = default)
    {
        if (command.Type != AiConsultationType.QuestionReview)
            return;

        var review = await reviews.GetAsync(command.ConsultationId, cancellationToken);
        if (review is null)
        {
            logger.LogWarning("AI consultation {ConsultationId} has no question review; ignoring it.", command.ConsultationId);
            return;
        }

        if (review.Status != QuestionReviewStatus.Pending)
        {
            logger.LogInformation(
                "Question review {ReviewId} is already {Status}; ignoring the AI completion.", review.Id, review.Status);
            return;
        }

        var now = DateTime.UtcNow;
        if (command.Status == AiConsultationOutcome.Failed)
        {
            review.CompleteFailed(command.Error, now);
        }
        else
        {
            var record = await records.ReadAsync(review, cancellationToken)
                ?? throw new InvalidOperationException($"The record of question review {review.Id} could not be read.");
            var items = QuestionReviewComparer.Compare(record.Input!, record.Output?.Question);
            review.Complete(items.Count, now);
        }

        try
        {
            await reviews.UpdateAsync(review, cancellationToken);
        }
        catch (QuestionReviewConcurrencyException)
        {
            // Changed meanwhile (e.g. expired by the timeout): if it is no longer pending, the
            // completion arrived late and is ignored (FR-011a).
            var current = await reviews.GetAsync(command.ConsultationId, cancellationToken);
            if (current is not null && current.Status != QuestionReviewStatus.Pending)
                return;
            throw;
        }

        logger.LogInformation("Question review {ReviewId} of question {QuestionId} is now {Status}.",
            review.Id, review.QuestionId, review.Status);
        await progress.NotifyAsync(review, cancellationToken);
    }
}

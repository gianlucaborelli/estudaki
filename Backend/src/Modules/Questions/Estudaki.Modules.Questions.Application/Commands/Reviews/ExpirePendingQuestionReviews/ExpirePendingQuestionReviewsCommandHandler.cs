using Estudaki.Commons.Core.CQRS;
using Estudaki.Modules.Questions.Application.Reviews;
using Estudaki.Modules.Questions.Domain.Entities;
using Estudaki.Modules.Questions.Domain.Repositories;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Estudaki.Modules.Questions.Application.Commands.Reviews.ExpirePendingQuestionReviews;

public sealed class ExpirePendingQuestionReviewsCommandHandler(
    IQuestionReviewRepository reviews,
    QuestionReviewProgressService progress,
    IOptions<QuestionReviewOptions> options,
    ILogger<ExpirePendingQuestionReviewsCommandHandler> logger) : ICommandHandler<ExpirePendingQuestionReviewsCommand, int>
{
    public async Task<int> HandleAsync(ExpirePendingQuestionReviewsCommand command, CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        var cutoff = now.AddMinutes(-options.Value.PendingTimeoutMinutes);
        var pending = await reviews.GetPendingRequestedBeforeAsync(cutoff, cancellationToken);

        var expired = new List<QuestionReviewRequest>();
        foreach (var review in pending)
        {
            if (!review.Expire(now))
                continue;
            try
            {
                await reviews.UpdateAsync(review, cancellationToken);
                expired.Add(review);
            }
            catch (QuestionReviewConcurrencyException)
            {
                // Completed by the AI at the same time: the completion wins.
            }
        }

        if (expired.Count == 0)
            return 0;

        logger.LogWarning("{Count} question reviews pending since before {Cutoff} expired with timeout.", expired.Count, cutoff);
        await progress.NotifyAsync(expired, cancellationToken);
        return expired.Count;
    }
}

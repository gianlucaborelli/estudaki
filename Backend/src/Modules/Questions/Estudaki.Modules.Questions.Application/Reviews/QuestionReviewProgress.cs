using Estudaki.Commons.Core.AI.Consultations;
using Estudaki.Modules.Questions.Domain.Entities;
using Estudaki.Modules.Questions.Domain.Repositories;
using Microsoft.Extensions.Logging;

namespace Estudaki.Modules.Questions.Application.Reviews;

/// <summary>
/// Situation of the latest review of one question (<c>None</c> when it never had one).
/// <paramref name="QuestionNumber"/> is the number in the public notice's exam, or null when not set.
/// </summary>
public sealed record QuestionReviewProgressItem(string QuestionId, int? QuestionNumber, Guid? LatestReviewId, string Status,
    string? Error);

/// <summary>Progress of the reviews of a public notice, counted on the latest review of each question.</summary>
public sealed record QuestionReviewProgress(QuestionReviewCounts Counts, IReadOnlyList<QuestionReviewProgressItem> Questions)
{
    public const string None = "None";

    public static QuestionReviewProgress Build(string publicNoticeId, IEnumerable<Question> questions,
        IEnumerable<QuestionReviewRequest> latestReviews)
    {
        var latest = latestReviews
            .GroupBy(review => review.QuestionId)
            .ToDictionary(group => group.Key, group => group.OrderByDescending(review => review.RequestedAt).First());

        var items = questions
            .DistinctBy(question => question.Id)
            .Select(question =>
            {
                var number = NumberIn(question, publicNoticeId);
                return latest.TryGetValue(question.Id, out var review)
                    ? new QuestionReviewProgressItem(question.Id, number, review.Id, review.Status.ToString(), review.Error)
                    : new QuestionReviewProgressItem(question.Id, number, null, None, null);
            })
            .ToList();

        var counts = new QuestionReviewCounts(
            items.Count(item => item.Status == nameof(QuestionReviewStatus.Pending)),
            items.Count(item => item.Status == nameof(QuestionReviewStatus.Failed)),
            items.Count(item => item.Status == nameof(QuestionReviewStatus.AwaitingDecision)),
            items.Count(item => item.Status == nameof(QuestionReviewStatus.Decided)),
            items.Count(item => item.Status == None));

        return new QuestionReviewProgress(counts, items);
    }

    /// <summary>Number of the question in an exam of the public notice; 0 means not set yet.</summary>
    private static int? NumberIn(Question question, string publicNoticeId)
    {
        var number = question.Exams.FirstOrDefault(exam => exam.PublicNoticeId == publicNoticeId)?.QuestionNumber;
        return number > 0 ? number : null;
    }
}

/// <summary>
/// Reads the progress of a public notice and pushes review updates to the open dialogs. A failure to
/// notify never fails the operation: the database is the source of truth.
/// </summary>
public sealed class QuestionReviewProgressService(
    IQuestionRepository questions,
    IQuestionReviewRepository reviews,
    IQuestionReviewNotifier notifier,
    ILogger<QuestionReviewProgressService> logger)
{
    public static string Reference(string publicNoticeId) => $"publicNotice:{publicNoticeId}";

    public async Task<QuestionReviewProgress> GetAsync(string publicNoticeId, CancellationToken cancellationToken = default)
    {
        var noticeQuestions = (await questions.GetByPublicNoticeId(publicNoticeId)).ToList();
        var latest = await reviews.GetLatestByQuestionsAsync(
            noticeQuestions.Select(question => question.Id).Distinct().ToList(), cancellationToken);
        return QuestionReviewProgress.Build(publicNoticeId, noticeQuestions, latest);
    }

    public async Task NotifyAsync(IReadOnlyCollection<QuestionReviewRequest> changed, CancellationToken cancellationToken = default)
    {
        foreach (var publicNotice in changed.GroupBy(review => review.PublicNoticeId))
        {
            try
            {
                var progress = await GetAsync(publicNotice.Key, cancellationToken);
                foreach (var review in publicNotice)
                    await notifier.NotifyAsync(new QuestionReviewUpdate(review.Id, review.QuestionId, review.PublicNoticeId,
                        review.Status.ToString(), review.Error, progress.Counts), cancellationToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogWarning(ex, "Could not notify the review updates of public notice {PublicNoticeId}.",
                    publicNotice.Key);
            }
        }
    }

    public Task NotifyAsync(QuestionReviewRequest changed, CancellationToken cancellationToken = default)
        => NotifyAsync([changed], cancellationToken);

    /// <summary>
    /// The message that asks the AI module to review the question. The category of the public notice
    /// selects the complementary prompts (#49); without it only the default prompt is used.
    /// </summary>
    public static AiConsultationRequested Request(QuestionReviewRequest review, string input, string? category) => new()
    {
        ConsultationId = review.Id,
        Type = review.Type,
        Input = input,
        Reference = Reference(review.PublicNoticeId),
        Category = category,
        RequestedBy = review.RequestedBy,
        RequestedAt = review.RequestedAt
    };
}

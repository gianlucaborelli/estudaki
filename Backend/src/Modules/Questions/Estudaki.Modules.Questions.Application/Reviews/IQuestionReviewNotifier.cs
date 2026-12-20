namespace Estudaki.Modules.Questions.Application.Reviews;

/// <summary>Number of questions of a public notice by the situation of their latest review.</summary>
public sealed record QuestionReviewCounts(int Pending, int Failed, int AwaitingDecision, int Decided, int None);

/// <summary>A review reached AwaitingDecision, Decided or Failed (sent to the open review dialogs).</summary>
public sealed record QuestionReviewUpdate(
    Guid ReviewId,
    string QuestionId,
    string PublicNoticeId,
    string Status,
    string? Error,
    QuestionReviewCounts Counts);

/// <summary>
/// Pushes review updates to whoever is watching a public notice (research R2). It is only a
/// trigger: the database stays the source of truth, so a lost update loses no data.
/// </summary>
public interface IQuestionReviewNotifier
{
    Task NotifyAsync(QuestionReviewUpdate update, CancellationToken cancellationToken = default);

    /// <summary>Updates of one public notice, until <paramref name="cancellationToken"/> is cancelled.</summary>
    IAsyncEnumerable<QuestionReviewUpdate> Subscribe(string publicNoticeId, CancellationToken cancellationToken = default);
}

using System.Text.Json;
using Estudaki.Commons.Core.CQRS;
using Estudaki.Modules.Questions.Application.Reviews;
using Estudaki.Modules.Questions.Domain.Entities;
using Estudaki.Modules.Questions.Domain.Repositories;
using FluentValidation;
using Microsoft.Extensions.Logging;

namespace Estudaki.Modules.Questions.Application.Commands.Reviews.RequestQuestionReview;

/// <summary>
/// Creates a pending review for one question and publishes the AI request. A question with a review
/// in progress is refused (FR-004); the unique index on open reviews resolves concurrent requests.
/// A failure to publish keeps the review as <c>Failed</c> with <c>publish_failed</c> (FR-005).
/// </summary>
public sealed class RequestQuestionReviewCommandHandler(
    IValidator<RequestQuestionReviewCommand> validator,
    IPublicNoticeRepository publicNotices,
    IQuestionRepository questions,
    IQuestionSupportRepository supports,
    IQuestionReviewNoteRepository notes,
    IQuestionReviewRepository reviews,
    IAiConsultationRequester requester,
    QuestionReviewProgressService progress,
    ILogger<RequestQuestionReviewCommandHandler> logger)
    : ICommandHandler<RequestQuestionReviewCommand, RequestQuestionReviewResult>
{
    private static readonly JsonSerializerOptions WebOptions = new(JsonSerializerDefaults.Web);

    public async Task<RequestQuestionReviewResult> HandleAsync(RequestQuestionReviewCommand command,
        CancellationToken cancellationToken = default)
    {
        await validator.ValidateAndThrowAsync(command, cancellationToken);

        var question = await questions.GetById(command.QuestionId);
        if (question is null)
            return RequestQuestionReviewResult.Fail(RequestQuestionReviewError.QuestionNotFound);

        var latest = await reviews.GetLatestByQuestionsAsync([question.Id], cancellationToken);
        if (latest.Any(review => review.IsInProgress))
            return RequestQuestionReviewResult.Fail(RequestQuestionReviewError.AlreadyInProgress);

        // All the exams of a question are booklets of the same public notice.
        var publicNoticeId = question.Exams.FirstOrDefault()?.PublicNoticeId ?? string.Empty;
        var publicNotice = await publicNotices.GetById(publicNoticeId);
        var review = QuestionReviewRequest.Create(question.Id, publicNoticeId, command.RequestedBy, DateTime.UtcNow);
        var inserted = await reviews.AddPendingAsync([review], cancellationToken);
        if (inserted.Count == 0)
            return RequestQuestionReviewResult.Fail(RequestQuestionReviewError.AlreadyInProgress);

        var supportIds = (question.QuestionSupports ?? []).Distinct().ToList();
        var questionSupports = await supports.GetByIds(supportIds);
        var reviewNotes = await notes.GetByTargetsAsync([question.Id], supportIds, cancellationToken);
        var input = JsonSerializer.Serialize(ReviewQuestionInputMapper.Map(question, questionSupports, reviewNotes), WebOptions);
        try
        {
            await requester.RequestAsync(QuestionReviewProgressService.Request(review, input, publicNotice?.ExamCategory), cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, "Could not publish the AI review {ReviewId} of question {QuestionId}.", review.Id, question.Id);
            review.PublishFailed(DateTime.UtcNow);
            await reviews.UpdateAsync(review, cancellationToken);
            await progress.NotifyAsync(review, cancellationToken);
        }

        logger.LogInformation("AI review {ReviewId} of question {QuestionId} requested: {Status}.",
            review.Id, question.Id, review.Status);
        return new RequestQuestionReviewResult(review.Id, review.Status.ToString(), null);
    }
}

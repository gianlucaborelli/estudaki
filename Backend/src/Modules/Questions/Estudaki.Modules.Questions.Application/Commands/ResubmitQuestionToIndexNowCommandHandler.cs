using Estudaki.Commons.Core.CQRS;
using Estudaki.Modules.Questions.Domain.Repositories;
using Estudaki.Modules.Questions.Domain.ValueObjects;

namespace Estudaki.Modules.Questions.Application.Commands;

/// <summary>
/// Publica (se preciso) uma questão de edital já publicado e reenvia o aviso ao IndexNow.
/// Serve para avisos que falharam e para questões incluídas depois da publicação do edital.
/// </summary>
public class ResubmitQuestionToIndexNowCommandHandler(
    IPublicNoticeRepository publicNotices,
    IQuestionRepository questions,
    IPublicationEventPublisher publisher)
    : ICommandHandler<ResubmitQuestionToIndexNowCommand, ResubmitQuestionToIndexNowResult>
{
    public async Task<ResubmitQuestionToIndexNowResult> HandleAsync(
        ResubmitQuestionToIndexNowCommand command,
        CancellationToken cancellationToken = default)
    {
        var question = await questions.GetById(command.QuestionId);
        if (question is null)
            return ResubmitQuestionToIndexNowResult.NotFound;

        if (question.IsPublished && question.IndexNowStatus == IndexNowStatus.Submitted)
            return ResubmitQuestionToIndexNowResult.AlreadySubmitted;

        var noticeIds = question.Exams.Select(exam => exam.PublicNoticeId)
            .Where(id => !string.IsNullOrWhiteSpace(id))
            .Distinct()
            .ToList();
        var notices = noticeIds.Count == 0 ? [] : await publicNotices.GetByIds(noticeIds);
        if (!notices.Any(notice => notice.IsPublished))
            return ResubmitQuestionToIndexNowResult.NoticeNotPublished;

        await questions.MarkIndexNowPendingAsync(question.Id, cancellationToken);
        try
        {
            await publisher.RequestIndexNowAsync([question.Id], cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return ResubmitQuestionToIndexNowResult.QueueUnavailable;
        }

        return ResubmitQuestionToIndexNowResult.Queued;
    }
}

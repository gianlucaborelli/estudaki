using Estudaki.Commons.Core.CQRS;
using Estudaki.Modules.Questions.Domain.Repositories;

namespace Estudaki.Modules.Questions.Application.Commands;

/// <summary>
/// Publica o edital e todas as suas questões na hora; o aviso ao IndexNow é só uma notificação
/// posterior, enviada em lotes, que não bloqueia a publicação.
/// </summary>
public class PublishPublicNoticeCommandHandler(
    IPublicNoticeRepository publicNotices,
    IQuestionRepository questions,
    IPublicationEventPublisher publisher) : ICommandHandler<PublishPublicNoticeCommand, PublishPublicNoticeResult>
{
    /// <summary>URLs por chamada ao IndexNow (o limite do protocolo é 10.000).</summary>
    public const int BatchSize = 1000;

    public async Task<PublishPublicNoticeResult> HandleAsync(
        PublishPublicNoticeCommand command,
        CancellationToken cancellationToken = default)
    {
        var publicNotice = await publicNotices.GetById(command.PublicNoticeId);
        if (publicNotice is null)
            return new PublishPublicNoticeResult(false, 0, false);

        await publicNotices.MarkPublishedAsync(publicNotice.Id, cancellationToken);
        var questionIds = await questions.PublishPublicNoticeQuestionsAsync(publicNotice.Id, cancellationToken);

        var queued = true;
        try
        {
            foreach (var batch in questionIds.Chunk(BatchSize))
                await publisher.RequestIndexNowAsync(batch, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            queued = false;
        }

        return new PublishPublicNoticeResult(true, questionIds.Count, queued);
    }
}

using Estudaki.Commons.Core.CQRS;
using Estudaki.Modules.Questions.Domain.Events;
using Estudaki.Modules.Questions.Domain.Repositories;

namespace Estudaki.Modules.Questions.Application.Commands;

public class PublishPublicNoticeCommandHandler(
    IPublicNoticeRepository publicNotices,
    IQuestionRepository questions,
    IPublicationEventPublisher publisher) : ICommandHandler<PublishPublicNoticeCommand, bool>
{
    public async Task<bool> HandleAsync(PublishPublicNoticeCommand command, CancellationToken cancellationToken = default)
    {
        var publicNotice = await publicNotices.GetById(command.PublicNoticeId);
        if (publicNotice is null) return false;

        await publicNotices.MarkPublishedAsync(publicNotice.Id, cancellationToken);
        var questionIds = (await questions.GetByPublicNoticeId(publicNotice.Id))
            .Select(question => question.Id).Distinct();

        foreach (var questionId in questionIds)
        {
            cancellationToken.ThrowIfCancellationRequested();
            await publisher.PublishAsync(new QuestionPublicationRequested
            {
                PublicNoticeId = publicNotice.Id,
                QuestionId = questionId
            }, cancellationToken);
        }

        return true;
    }
}

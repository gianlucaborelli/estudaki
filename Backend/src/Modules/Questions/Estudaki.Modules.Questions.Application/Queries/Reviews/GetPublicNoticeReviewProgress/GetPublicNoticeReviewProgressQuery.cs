using Estudaki.Commons.Core.CQRS;
using Estudaki.Modules.Questions.Application.Reviews;
using Estudaki.Modules.Questions.Domain.Repositories;
using MongoDB.Bson;

namespace Estudaki.Modules.Questions.Application.Queries.Reviews.GetPublicNoticeReviewProgress;

/// <summary>Progress of the reviews of a public notice; null when it does not exist.</summary>
public sealed record GetPublicNoticeReviewProgressQuery(string PublicNoticeId) : IQuery<QuestionReviewProgress?>;

public sealed class GetPublicNoticeReviewProgressQueryHandler(
    IPublicNoticeRepository publicNotices,
    QuestionReviewProgressService progress) : IQueryHandler<GetPublicNoticeReviewProgressQuery, QuestionReviewProgress?>
{
    public async Task<QuestionReviewProgress?> HandleAsync(GetPublicNoticeReviewProgressQuery query,
        CancellationToken cancellationToken = default)
    {
        if (!ObjectId.TryParse(query.PublicNoticeId, out _) || await publicNotices.GetById(query.PublicNoticeId) is null)
            return null;

        return await progress.GetAsync(query.PublicNoticeId, cancellationToken);
    }
}

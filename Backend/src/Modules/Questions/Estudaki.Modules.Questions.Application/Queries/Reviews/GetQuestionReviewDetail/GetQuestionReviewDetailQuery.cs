using Estudaki.Commons.Core.CQRS;
using Estudaki.Modules.Questions.Application.Reviews;
using Estudaki.Modules.Questions.Domain.Repositories;

namespace Estudaki.Modules.Questions.Application.Queries.Reviews.GetQuestionReviewDetail;

public sealed record GetQuestionReviewDetailQuery(Guid ReviewId) : IQuery<QuestionReviewDetailResult>;

public sealed class GetQuestionReviewDetailQueryHandler(
    IQuestionReviewRepository reviews,
    QuestionReviewDetailService details) : IQueryHandler<GetQuestionReviewDetailQuery, QuestionReviewDetailResult>
{
    public async Task<QuestionReviewDetailResult> HandleAsync(GetQuestionReviewDetailQuery query,
        CancellationToken cancellationToken = default)
    {
        var review = await reviews.GetAsync(query.ReviewId, cancellationToken);
        if (review is null)
            return QuestionReviewDetailResult.Fail(QuestionReviewDetailError.ReviewNotFound);

        var (context, error) = await details.LoadAsync(review, cancellationToken: cancellationToken);
        if (context is null)
            return QuestionReviewDetailResult.Fail(error!.Value);

        return new QuestionReviewDetailResult(await details.BuildAsync(context, cancellationToken), null);
    }
}

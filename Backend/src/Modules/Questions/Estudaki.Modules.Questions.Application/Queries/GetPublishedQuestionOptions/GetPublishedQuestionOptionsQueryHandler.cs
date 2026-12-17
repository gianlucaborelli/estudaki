using Estudaki.Commons.Core.CQRS;
using Estudaki.Modules.Questions.Domain.Repositories;

namespace Estudaki.Modules.Questions.Application.Queries.GetPublishedQuestionOptions;

public sealed class GetPublishedQuestionOptionsQueryHandler(IQuestionRepository questions)
    : IQueryHandler<GetPublishedQuestionOptionsQuery, IReadOnlyList<string>?>
{
    public async Task<IReadOnlyList<string>?> HandleAsync(
        GetPublishedQuestionOptionsQuery query,
        CancellationToken cancellationToken = default)
    {
        var question = await questions.GetById(query.QuestionId);
        if (question is not { IsPublished: true })
            return null;

        return question.Choices?
            .Select(choice => choice.Option)
            .Where(option => !string.IsNullOrWhiteSpace(option))
            .Select(option => option!)
            .ToList() ?? [];
    }
}

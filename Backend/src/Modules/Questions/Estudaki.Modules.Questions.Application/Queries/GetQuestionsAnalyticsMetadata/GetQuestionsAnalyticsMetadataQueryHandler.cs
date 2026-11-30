using Estudaki.Commons.Core.CQRS;
using Estudaki.Modules.Questions.Application.DTOs;
using Estudaki.Modules.Questions.Domain.Repositories;

namespace Estudaki.Modules.Questions.Application.Queries.GetQuestionsAnalyticsMetadata;

public sealed class GetQuestionsAnalyticsMetadataQueryHandler(
    IQuestionRepository questionRepository,
    IPublicNoticeRepository publicNoticeRepository)
    : IQueryHandler<GetQuestionsAnalyticsMetadataQuery, IReadOnlyList<QuestionAnalyticsMetadataDto>>
{
    public async Task<IReadOnlyList<QuestionAnalyticsMetadataDto>> HandleAsync(
        GetQuestionsAnalyticsMetadataQuery query,
        CancellationToken cancellationToken = default)
    {
        var ids = query.QuestionIds
            .Where(id => !string.IsNullOrWhiteSpace(id))
            .Distinct()
            .ToList();

        if (ids.Count == 0)
            return [];

        var questions = await questionRepository.GetManyById(ids);
        var publicNoticeIds = questions
            .SelectMany(question => question.Exams)
            .Select(exam => exam.PublicNoticeId)
            .Where(id => !string.IsNullOrWhiteSpace(id))
            .Distinct()
            .ToList();
        var publicNotices = publicNoticeIds.Count == 0
            ? []
            : await publicNoticeRepository.GetByIds(publicNoticeIds);

        return questions.Select(question =>
        {
            var exam = question.Exams.FirstOrDefault();
            var publicNotice = exam is null
                ? null
                : publicNotices.FirstOrDefault(item => item.Id == exam.PublicNoticeId);

            return new QuestionAnalyticsMetadataDto(
                question.Id,
                publicNotice?.Year ?? 0,
                exam?.ExamCategory ?? publicNotice?.ExamCategory,
                exam?.ExaminerOrganization ?? publicNotice?.ExaminerOrganization,
                exam?.ContractingOrganization ?? publicNotice?.ContractingOrganization,
                question.MainArea,
                question.Choices?
                    .Select(choice => new QuestionChoiceAnalyticsMetadataDto(choice.Option, choice.IsCorrect))
                    .ToList() ?? []);
        }).ToList();
    }
}

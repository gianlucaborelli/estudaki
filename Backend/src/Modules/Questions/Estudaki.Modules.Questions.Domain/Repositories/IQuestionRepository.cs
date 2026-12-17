using Estudaki.Commons.Core.Data.Repository;
using Estudaki.Modules.Questions.Domain.Common;
using Estudaki.Modules.Questions.Domain.Entities;

namespace Estudaki.Modules.Questions.Domain.Repositories;

public interface IQuestionRepository : IRepository<Question>
{
    /// <summary>Publica todas as questões do edital e marca o aviso ao IndexNow como pendente. Devolve os ids.</summary>
    Task<List<string>> PublishPublicNoticeQuestionsAsync(string publicNoticeId, CancellationToken cancellationToken = default);
    /// <summary>Publica a questão (se ainda não estiver) e marca o aviso ao IndexNow como pendente.</summary>
    Task MarkIndexNowPendingAsync(string questionId, CancellationToken cancellationToken = default);
    Task SetIndexNowResultAsync(IReadOnlyCollection<string> questionIds, string status, int? httpStatus, CancellationToken cancellationToken = default);
    Task<IReadOnlyDictionary<string, QuestionPublicationCount>> CountPublicationByPublicNoticeAsync(IReadOnlyCollection<string> publicNoticeIds, CancellationToken cancellationToken = default);
    Task<FilterParameters> FindFilterParametersAsync();
    Task<(List<Question> Questions, long TotalCount)> FindQuestionsPaginatedAsync(FilterParameters searchParameter);
    Task<List<Question>> GetByExamId(string examId);
    Task<(List<Question> Questions, long TotalCount)> GetByExamIdPaged(string examId, int page, int pageSize, string? sortLabel, string? sortDirection);
    Task<List<Question>> GetManyById(List<string> questionIds);
    Task<List<Question>> GetByPublicNoticeId(string publicNoticeId);
    Task<List<(string QuestionId, DateTime CreatedAt)>> GetPublishedQuestionsForSitemapAsync();
}

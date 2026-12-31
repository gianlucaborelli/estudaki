using Estudaki.Commons.Core.Data.Repository;
using Estudaki.Modules.Questions.Domain.Common;
using Estudaki.Modules.Questions.Domain.Entities;
using Estudaki.Modules.Questions.Domain.ValueObjects;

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

    // Conditional writes of the AI review (#15): each one changes the field only if it still holds
    // the expected value, and returns whether it changed. A false means the question changed meanwhile.
    Task<bool> UpdateStatementIfUnchangedAsync(string questionId, string? expected, string value, CancellationToken cancellationToken = default);
    Task<bool> UpdateChoiceExplanationIfUnchangedAsync(string questionId, string option, string? expected, string value, CancellationToken cancellationToken = default);
    Task<bool> UpdateMainAreaIfUnchangedAsync(string questionId, string expected, string value, CancellationToken cancellationToken = default);
    Task<bool> UpdateSubAreasIfUnchangedAsync(string questionId, string[] expected, string[] value, CancellationToken cancellationToken = default);
    // Conditional writes of the unification (#48): they only act while the question has the exams it had when read.
    /// <summary>Replaces only the exams of the question; the content is never touched.</summary>
    Task<bool> SetExamsIfUnchangedAsync(string questionId, IReadOnlyCollection<string> expectedExamIds, List<QuestionExam> exams, CancellationToken cancellationToken = default);
    Task<bool> RemoveIfUnchangedAsync(string questionId, IReadOnlyCollection<string> expectedExamIds, CancellationToken cancellationToken = default);
    /// <summary>How many questions use the support text (FR-019).</summary>
    Task<long> CountByQuestionSupportAsync(string questionSupportId, CancellationToken cancellationToken = default);
}

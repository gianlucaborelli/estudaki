using Estudaki.Modules.Questions.Domain.Common;
using Estudaki.Modules.Questions.Domain.Entities;
using Estudaki.Modules.Questions.Domain.Repositories;

namespace Estudaki.Modules.Questions.Tests.Fakes;

public class FakeQuestionRepository : InMemoryRepository<Question>, IQuestionRepository
{
    public Task<FilterParameters> FindFilterParametersAsync() => throw new NotSupportedException();

    public Task<(List<Question> Questions, long TotalCount)> FindQuestionsPaginatedAsync(FilterParameters searchParameter) =>
        throw new NotSupportedException();

    public Task<List<Question>> GetByExamId(string examId) => throw new NotSupportedException();

    public Task<(List<Question> Questions, long TotalCount)> GetByExamIdPaged(
        string examId, int page, int pageSize, string? sortLabel, string? sortDirection) =>
        throw new NotSupportedException();

    public Task<List<Question>> GetManyById(List<string> questionIds) => throw new NotSupportedException();

    public Task<List<Question>> GetByPublicNoticeId(string publicNoticeId) => throw new NotSupportedException();

    public Task<List<(string QuestionId, DateTime CreatedAt)>> GetPublishedQuestionsForSitemapAsync() =>
        throw new NotSupportedException();

    public Task<List<string>> PublishPublicNoticeQuestionsAsync(string publicNoticeId, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();

    public Task MarkIndexNowPendingAsync(string questionId, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();

    public Task SetIndexNowResultAsync(IReadOnlyCollection<string> questionIds, string status, int? httpStatus, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();

    public Task<IReadOnlyDictionary<string, QuestionPublicationCount>> CountPublicationByPublicNoticeAsync(IReadOnlyCollection<string> publicNoticeIds, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();
}

public class FakePublicNoticeRepository : InMemoryRepository<PublicNotice>, IPublicNoticeRepository
{
    public Task<(List<PublicNotice> items, long totalItems)> GetPublicNoticesByFilters(
        int page, int pageSize, string? search, string? category, string? sortLabel, string? sortDirection) =>
        throw new NotSupportedException();

    public Task<List<PublicNotice>> GetByIds(List<string> ids) => throw new NotSupportedException();

    public Task<List<PublicNotice>> GetPublicNoticesList() => throw new NotSupportedException();

    public Task<PublicNotice> GetPublicNoticeByExamId(string examId) => throw new NotSupportedException();

    public Task<PublicNotice> GetByExamId(string examId) => throw new NotSupportedException();

    public Task MarkPublishedAsync(string publicNoticeId, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();
}

public class FakeQuestionSupportRepository : InMemoryRepository<QuestionSupport>, IQuestionSupportRepository
{
    public Task<List<QuestionSupport>> GetAllByPublicNoticeIdAsync(string publicNoticeId) =>
        throw new NotSupportedException();

    public Task<(List<QuestionSupport> items, long totalItems)> GetByPublicNoticeIdPagedAsync(
        string publicNoticeId, int page, int pageSize, string? sortLabel, string? sortDirection) =>
        throw new NotSupportedException();

    public Task<List<QuestionSupport>> GetByIds(List<string> ids) =>
        Task.FromResult(Items.Where(item => ids.Contains(item.Id)).ToList());
}

public class FakeQuestionIssueRepository : InMemoryRepository<QuestionIssue>, IQuestionIssueRepository
{
}

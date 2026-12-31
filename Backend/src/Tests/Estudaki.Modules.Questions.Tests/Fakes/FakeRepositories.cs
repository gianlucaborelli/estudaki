using Estudaki.Modules.Questions.Domain.Common;
using Estudaki.Modules.Questions.Domain.Entities;
using Estudaki.Modules.Questions.Domain.Repositories;
using Estudaki.Modules.Questions.Domain.ValueObjects;

namespace Estudaki.Modules.Questions.Tests.Fakes;

public class FakeQuestionRepository : InMemoryRepository<Question>, IQuestionRepository
{
    public Task<FilterParameters> FindFilterParametersAsync() => throw new NotSupportedException();

    public Task<(List<Question> Questions, long TotalCount)> FindQuestionsPaginatedAsync(FilterParameters searchParameter) =>
        throw new NotSupportedException();

    public Task<List<Question>> GetByExamId(string examId) =>
        Task.FromResult(Items.Where(question => question.Exams.Any(exam => exam.ExamId == examId)).ToList());

    public Task<(List<Question> Questions, long TotalCount)> GetByExamIdPaged(
        string examId, int page, int pageSize, string? sortLabel, string? sortDirection)
    {
        var questions = Items.Where(question => question.Exams.Any(exam => exam.ExamId == examId)).ToList();
        return Task.FromResult((questions, (long)questions.Count));
    }

    public Task<List<Question>> GetManyById(List<string> questionIds) =>
        Task.FromResult(Items.Where(question => questionIds.Contains(question.Id)).ToList());

    public Task<List<Question>> GetByPublicNoticeId(string publicNoticeId) =>
        Task.FromResult(Items.Where(question => question.Exams.Any(exam => exam.PublicNoticeId == publicNoticeId)).ToList());

    public Task<List<(string QuestionId, DateTime CreatedAt)>> GetPublishedQuestionsForSitemapAsync() =>
        throw new NotSupportedException();

    public Task<List<string>> PublishPublicNoticeQuestionsAsync(string publicNoticeId, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();

    public Task MarkIndexNowPendingAsync(string questionId, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();

    public List<(IReadOnlyCollection<string> QuestionIds, string Status, int? HttpStatus)> IndexNowResults { get; } = [];

    public Task SetIndexNowResultAsync(IReadOnlyCollection<string> questionIds, string status, int? httpStatus, CancellationToken cancellationToken = default)
    {
        IndexNowResults.Add((questionIds, status, httpStatus));
        return Task.CompletedTask;
    }

    public Task<IReadOnlyDictionary<string, QuestionPublicationCount>> CountPublicationByPublicNoticeAsync(IReadOnlyCollection<string> publicNoticeIds, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();

    /// <summary>Simulates someone editing the question between the read and the conditional write.</summary>
    public bool FailConditionalWrites { get; set; }

    private Task<bool> UpdateIf(string questionId, Func<Question, bool> unchanged, Action<Question> apply)
    {
        var question = Items.FirstOrDefault(item => item.Id == questionId);
        if (FailConditionalWrites || question is null || !unchanged(question))
            return Task.FromResult(false);
        apply(question);
        return Task.FromResult(true);
    }

    public Task<bool> UpdateStatementIfUnchangedAsync(string questionId, string? expected, string value, CancellationToken cancellationToken = default)
        => UpdateIf(questionId, question => question.Statement == expected, question => question.Statement = value);

    public Task<bool> UpdateChoiceExplanationIfUnchangedAsync(string questionId, string option, string? expected, string value, CancellationToken cancellationToken = default)
        => UpdateIf(questionId,
            question => (question.Choices ?? []).Any(choice => choice.Option == option && choice.Explanation == expected),
            question => question.Choices!.First(choice => choice.Option == option).Explanation = value);

    public Task<bool> UpdateMainAreaIfUnchangedAsync(string questionId, string expected, string value, CancellationToken cancellationToken = default)
        => UpdateIf(questionId, question => question.MainArea == expected, question => question.MainArea = value);

    public Task<bool> UpdateSubAreasIfUnchangedAsync(string questionId, string[] expected, string[] value, CancellationToken cancellationToken = default)
        => UpdateIf(questionId, question => question.SubAreas.SequenceEqual(expected), question => question.SubAreas = value);

    /// <summary>Questions whose removal throws, as if the database had failed.</summary>
    public HashSet<string> FailRemovalOf { get; } = [];

    /// <summary>Questions another person removes just before this removal.</summary>
    public HashSet<string> RemovedElsewhere { get; } = [];

    public Action<string>? BeforeRemoval { get; set; }

    private static bool HasExams(Question question, IReadOnlyCollection<string> examIds)
        => question.Exams.Select(exam => exam.ExamId).Order().SequenceEqual(examIds.Order());

    public Task<bool> SetExamsIfUnchangedAsync(string questionId, IReadOnlyCollection<string> expectedExamIds, List<QuestionExam> exams, CancellationToken cancellationToken = default)
        => UpdateIf(questionId, question => HasExams(question, expectedExamIds), question => question.Exams = exams);

    public Task<bool> RemoveIfUnchangedAsync(string questionId, IReadOnlyCollection<string> expectedExamIds, CancellationToken cancellationToken = default)
    {
        BeforeRemoval?.Invoke(questionId);
        if (FailRemovalOf.Contains(questionId))
            throw new TimeoutException("Database unavailable.");
        if (RemovedElsewhere.Contains(questionId))
            Items.RemoveAll(question => question.Id == questionId);
        return Task.FromResult(Items.RemoveAll(question => question.Id == questionId && HasExams(question, expectedExamIds)) > 0);
    }

    public Task<long> CountByQuestionSupportAsync(string questionSupportId, CancellationToken cancellationToken = default)
        => Task.FromResult((long)Items.Count(question => question.QuestionSupports?.Contains(questionSupportId) == true));
}

public class FakePublicNoticeRepository : InMemoryRepository<PublicNotice>, IPublicNoticeRepository
{
    public Task<(List<PublicNotice> items, long totalItems)> GetPublicNoticesByFilters(
        int page, int pageSize, string? search, string? category, string? sortLabel, string? sortDirection) =>
        throw new NotSupportedException();

    public Task<List<PublicNotice>> GetByIds(List<string> ids) => throw new NotSupportedException();

    public Task<List<PublicNotice>> GetPublicNoticesList() => throw new NotSupportedException();

    public Task<PublicNotice> GetPublicNoticeByExamId(string examId) => GetByExamId(examId);

    public Task<PublicNotice> GetByExamId(string examId) =>
        Task.FromResult(Items.FirstOrDefault(notice => notice.Exams.Any(exam => exam.Id == examId))!);

    public Task MarkPublishedAsync(string publicNoticeId, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();
}

public class FakeQuestionSupportRepository : InMemoryRepository<QuestionSupport>, IQuestionSupportRepository
{
    public Task<List<QuestionSupport>> GetAllByPublicNoticeIdAsync(string publicNoticeId) =>
        Task.FromResult(Items.Where(item => item.PublicNoticeId == publicNoticeId).ToList());

    public Task<(List<QuestionSupport> items, long totalItems)> GetByPublicNoticeIdPagedAsync(
        string publicNoticeId, int page, int pageSize, string? sortLabel, string? sortDirection) =>
        throw new NotSupportedException();

    public Task<List<QuestionSupport>> GetByIds(List<string> ids) =>
        Task.FromResult(Items.Where(item => ids.Contains(item.Id)).ToList());

    public Task<bool> UpdateContentIfUnchangedAsync(string questionSupportId, string? expected, string value, CancellationToken cancellationToken = default)
    {
        var support = Items.FirstOrDefault(item => item.Id == questionSupportId);
        if (support is null || support.Content != expected)
            return Task.FromResult(false);
        support.Content = value;
        return Task.FromResult(true);
    }
}

public class FakeAreaRepository : InMemoryRepository<Area>, IAreaRepository
{
    public Task AddAsync(Area area)
    {
        Items.Add(area);
        return Task.CompletedTask;
    }

    public Task UpdateAsync(Area area) => Update(area);

    public Task<Area?> GetByIdAsync(string id) => Task.FromResult(Items.FirstOrDefault(area => area.Id == id));

    public Task<PagedResult<Area>> GetPaginatedAsync(AreaType type, string? name, int pageNumber, int pageSize) => throw new NotSupportedException();

    public Task<IReadOnlyCollection<string>> GetExistingNamesAsync(AreaType type, IReadOnlyCollection<string> names, CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyCollection<string>>(Items
            .Where(area => area.Type == type.ToString() && names.Contains(area.Name))
            .Select(area => area.Name)
            .Distinct()
            .ToList());

    public Task AddMissingAsync(AreaType type, IReadOnlyCollection<string> names, CancellationToken cancellationToken = default)
    {
        foreach (var name in names.Distinct())
            if (!Items.Any(area => area.Type == type.ToString() && area.Name == name))
                Items.Add(Area.Create(name, type));
        return Task.CompletedTask;
    }
}

public class FakeQuestionIssueRepository : InMemoryRepository<QuestionIssue>, IQuestionIssueRepository
{
}

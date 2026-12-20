using System.Text.Json;
using Estudaki.Commons.Core.AI.Consultations;
using Estudaki.Commons.Core.Models;
using Estudaki.Commons.Storage.Json;
using Estudaki.Modules.Questions.Application.Reviews;
using Estudaki.Modules.Questions.Domain.Entities;
using Estudaki.Modules.Questions.Domain.Repositories;
using Microsoft.Extensions.Logging.Abstractions;

namespace Estudaki.Modules.Questions.Tests.Fakes;

public sealed class FakeQuestionReviewRepository : IQuestionReviewRepository
{
    public List<QuestionReviewRequest> Items { get; } = [];
    public HashSet<string> ConflictOnInsert { get; } = [];
    public int Updates { get; private set; }
    public Queue<DecisionSaveResult> DecisionResults { get; } = new();
    public Action<QuestionReviewRequest>? BeforeUpdate { get; set; }
    public bool ThrowConcurrencyOnUpdate { get; set; }

    public Task<IReadOnlyList<QuestionReviewRequest>> AddPendingAsync(IReadOnlyList<QuestionReviewRequest> reviews,
        CancellationToken cancellationToken = default)
    {
        var inserted = new List<QuestionReviewRequest>();
        foreach (var review in reviews)
        {
            var open = Items.Any(item => item.QuestionId == review.QuestionId && item.Type == review.Type && item.IsInProgress);
            if (open || ConflictOnInsert.Contains(review.QuestionId))
                continue;
            Items.Add(review);
            inserted.Add(review);
        }

        return Task.FromResult<IReadOnlyList<QuestionReviewRequest>>(inserted);
    }

    public Task<QuestionReviewRequest?> GetAsync(Guid id, CancellationToken cancellationToken = default)
        => Task.FromResult(Items.FirstOrDefault(item => item.Id == id));

    public Task<IReadOnlyList<QuestionReviewRequest>> GetLatestByQuestionsAsync(IReadOnlyCollection<string> questionIds,
        CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<QuestionReviewRequest>>(Items
            .Where(item => questionIds.Contains(item.QuestionId))
            .GroupBy(item => item.QuestionId)
            .Select(group => group.OrderByDescending(item => item.RequestedAt).ThenByDescending(item => item.Id).First())
            .ToList());

    public Task<IReadOnlyList<QuestionReviewRequest>> GetHistoryAsync(string questionId, CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<QuestionReviewRequest>>(Items
            .Where(item => item.QuestionId == questionId)
            .OrderByDescending(item => item.RequestedAt)
            .ThenByDescending(item => item.Id)
            .ToList());

    public Task<IReadOnlyList<QuestionReviewRequest>> GetPendingRequestedBeforeAsync(DateTime requestedBefore,
        CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<QuestionReviewRequest>>(Items
            .Where(item => item.Status == QuestionReviewStatus.Pending && item.RequestedAt < requestedBefore)
            .ToList());

    public Task UpdateAsync(QuestionReviewRequest review, CancellationToken cancellationToken = default)
    {
        BeforeUpdate?.Invoke(review);
        if (ThrowConcurrencyOnUpdate)
            throw new QuestionReviewConcurrencyException(review.Id);
        Updates++;
        return Task.CompletedTask;
    }

    /// <summary>Review notes saved with the decisions (the "table" shared with <see cref="FakeQuestionReviewNoteRepository"/>).</summary>
    public List<QuestionReviewNote> Notes { get; } = [];

    public Task<DecisionSaveResult> SaveDecisionAsync(QuestionReviewRequest review, IReadOnlyCollection<QuestionReviewNote> notes,
        CancellationToken cancellationToken = default)
    {
        var result = DecisionResults.Count > 0 ? DecisionResults.Dequeue() : DecisionSaveResult.Saved;
        if (result == DecisionSaveResult.Saved)
            Notes.AddRange(notes);
        return Task.FromResult(result);
    }
}

public sealed class FakeQuestionReviewNoteRepository(List<QuestionReviewNote> notes) : IQuestionReviewNoteRepository
{
    public Task<IReadOnlyList<QuestionReviewNote>> GetByTargetsAsync(IReadOnlyCollection<string> questionIds,
        IReadOnlyCollection<string> supportIds, CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<QuestionReviewNote>>(notes
            .Where(note => (note.TargetType == ReviewNoteTarget.Question && questionIds.Contains(note.TargetId))
                           || (note.TargetType == ReviewNoteTarget.QuestionSupport && supportIds.Contains(note.TargetId)))
            .OrderByDescending(note => note.CreatedAt)
            .ToList());
}

public sealed class FakeAiConsultationRequester : IAiConsultationRequester
{
    public List<AiConsultationRequested> Requests { get; } = [];
    public HashSet<int> FailOnCalls { get; } = [];
    public bool FailAll { get; set; }
    private int _calls;

    public Task RequestAsync(AiConsultationRequested request, CancellationToken cancellationToken = default)
    {
        _calls++;
        if (FailAll || FailOnCalls.Contains(_calls))
            throw new InvalidOperationException("broker down");
        Requests.Add(request);
        return Task.CompletedTask;
    }
}

public sealed class RecordingNotifier : IQuestionReviewNotifier
{
    public List<QuestionReviewUpdate> Updates { get; } = [];

    public Task NotifyAsync(QuestionReviewUpdate update, CancellationToken cancellationToken = default)
    {
        Updates.Add(update);
        return Task.CompletedTask;
    }

    public IAsyncEnumerable<QuestionReviewUpdate> Subscribe(string publicNoticeId, CancellationToken cancellationToken = default)
        => throw new NotSupportedException();
}

/// <summary>Bucket kept in memory as JSON text per key; <see cref="FailReads"/> simulates an outage.</summary>
public sealed class InMemoryJsonStorage : IJsonStorage
{
    private static readonly JsonSerializerOptions Web = new(JsonSerializerDefaults.Web);

    public Dictionary<string, string> Objects { get; } = [];
    public bool FailReads { get; set; }

    public void PutRecord<TInput, TOutput>(AiConsultationRecord<TInput, TOutput> record)
        => Objects[BuildJsonKey(AiConsultationStorage.Schema, AiConsultationStorage.TypeName(record.Type),
            AiConsultationStorage.Id(record.ConsultationId))] = JsonSerializer.Serialize(record, Web);

    public string BuildJsonKey(string schemaName, string typeName, string id, string chunkName = IJsonStorage.DefaultChunkName)
        => $"{schemaName}/{typeName}/{id}/{chunkName}.json";

    public Task<ServiceResponse<T>> GetJsonAsync<T>(string schemaName, string typeName, string id,
        string chunkName = IJsonStorage.DefaultChunkName, CancellationToken cancellationToken = default)
    {
        var key = BuildJsonKey(schemaName, typeName, id, chunkName);
        return Task.FromResult(!FailReads && Objects.TryGetValue(key, out var json)
            ? ServiceResponse<T>.Ok(JsonSerializer.Deserialize<T>(json, Web)!)
            : ServiceResponse<T>.Fail("not found"));
    }

    public Task<ServiceResponse<string>> PutJsonAsync<T>(T value, string schemaName, string typeName, string id, string chunkName = IJsonStorage.DefaultChunkName, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public Task<ServiceResponse<string>> PutJsonFileAsync(Stream stream, string schemaName, string typeName, string id, string chunkName = IJsonStorage.DefaultChunkName, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public Task<ServiceResponse<string>> PutJsonFileAsync(JsonStoragePutRequest request, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public IAsyncEnumerable<ServiceResponse<string>> GetJsonFileChunksAsync(Stream stream, string schemaName, string typeName, string id, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public IAsyncEnumerable<ServiceResponse<string>> GetJsonFileChunksAsync(JsonStorageGetRequest request, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public Task<ServiceResponse<IReadOnlyList<string>>> GetJsonKeyListAsync(string schemaName, string typeName, string id, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public Task<ServiceResponse> DownloadAsync(string key, Stream destination, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public Task<ServiceResponse<T>> GetJsonByKeyAsync<T>(string key, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public IAsyncEnumerable<ServiceResponse<T>> GetJsonChunksAsync<T>(string schemaName, string typeName, string id, CancellationToken cancellationToken = default) => throw new NotSupportedException();
}

/// <summary>Everything a review handler needs, wired with fakes.</summary>
public sealed class ReviewTestContext
{
    public FakePublicNoticeRepository PublicNotices { get; } = new();
    public FakeQuestionRepository Questions { get; } = new();
    public FakeQuestionSupportRepository Supports { get; } = new();
    public FakeQuestionReviewRepository Reviews { get; } = new();
    public FakeAiConsultationRequester Requester { get; } = new();
    public RecordingNotifier Notifier { get; } = new();
    public InMemoryJsonStorage Storage { get; } = new();
    public FakeAreaRepository Areas { get; } = new();
    public FakeQuestionReviewNoteRepository Notes => new(Reviews.Notes);

    /// <summary>Adds a review note as if a change had been rejected with it.</summary>
    public QuestionReviewNote AddNote(ReviewNoteTarget targetType, string targetId, string field, string note)
    {
        var created = QuestionReviewNote.Create(targetType, targetId, field, "o ", string.Empty, "com os ", "países",
            note, Guid.NewGuid(), "ana", DateTime.UtcNow);
        Reviews.Notes.Add(created);
        return created;
    }

    public QuestionReviewProgressService Progress
        => new(Questions, Reviews, Notifier, NullLogger<QuestionReviewProgressService>.Instance);

    public QuestionReviewRecordReader Records => new(Storage);

    public PublicNotice AddPublicNotice()
    {
        var notice = new PublicNotice { Id = MongoDB.Bson.ObjectId.GenerateNewId().ToString() };
        PublicNotices.Add(notice);
        return notice;
    }

    public Question AddQuestion(PublicNotice notice, Action<Question>? configure = null)
    {
        var question = QuestionBuilder.Build(isPublished: false);
        question.Exams[0].PublicNoticeId = notice.Id;
        configure?.Invoke(question);
        Questions.Add(question);
        return question;
    }

    public QuestionReviewRequest AddReview(Question question, Action<QuestionReviewRequest>? configure = null,
        DateTime? requestedAt = null)
    {
        var review = QuestionReviewRequest.Create(question.Id, question.Exams[0].PublicNoticeId,
            "user-1", requestedAt ?? DateTime.UtcNow);
        configure?.Invoke(review);
        Reviews.Items.Add(review);
        return review;
    }
}

/// <summary>Builds reviews that already went through the AI, with the record in the in-memory bucket.</summary>
public static class ReviewScenarios
{
    public static QuestionReviewDetailService Details(this ReviewTestContext context)
        => new(context.Questions, context.Supports, context.Records);

    /// <summary>A review awaiting decision whose AI output is the current question changed by <paramref name="correct"/>.</summary>
    public static QuestionReviewRequest AwaitingReview(this ReviewTestContext context, Question question,
        Action<Estudaki.Commons.Core.AI.Consultations.QuestionReview.ReviewQuestionInput> correct)
    {
        var supports = context.Supports.Items;
        var input = ReviewQuestionInputMapper.Map(question, supports);
        var corrected = ReviewQuestionInputMapper.Map(question, supports);
        correct(corrected);
        var review = context.AddReview(question);
        context.Storage.PutRecord(new AiConsultationRecord<
            Estudaki.Commons.Core.AI.Consultations.QuestionReview.ReviewQuestionInput,
            Estudaki.Commons.Core.AI.Consultations.QuestionReview.QuestionReview>
        {
            ConsultationId = review.Id,
            Type = AiConsultationType.QuestionReview,
            Input = input,
            Output = new Estudaki.Commons.Core.AI.Consultations.QuestionReview.QuestionReview
            {
                Question = corrected,
                HasDefects = true,
                Summary = "Erros de OCR",
                Defects = [new() { Type = "OCR", Description = "Letras trocadas", Severity = "Média" }]
            }
        });
        var items = Estudaki.Modules.Questions.Domain.Reviews.QuestionReviewComparer.Compare(input, corrected);
        review.Complete(items.Count, DateTime.UtcNow);
        return review;
    }
}

public static class ReviewDecisionTestExtensions
{
    /// <summary>Decides an item that has a single change (shortcut for tests of the review lifecycle).</summary>
    public static QuestionReviewDecision Decide(this QuestionReviewRequest review, string field, ReviewDecision decision,
        string decidedBy, IReadOnlyCollection<string> itemFields, DateTime now)
        => review.Decide(field, [new QuestionReviewChangeDecision("c1", decision, "antes", "depois")], decidedBy, itemFields, now);
}

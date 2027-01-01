using System.Text.Json;
using Estudaki.Commons.Core.AI;
using Estudaki.Commons.Core.AI.Consultations;
using Estudaki.Commons.Core.AI.Prompts;
using Estudaki.Modules.Ai.Application.Consultations;
using Estudaki.Modules.Ai.Application.Prompts;
using Estudaki.Modules.Ai.Domain.Entities;
using Estudaki.Modules.Ai.Tests.Fakes;
using Microsoft.Extensions.Logging.Abstractions;

namespace Estudaki.Modules.Ai.Tests;

public class RunAiConsultationCommandHandlerTests
{
    private const string PromptText = "Review the question.";
    private const string Input = """{"id":"q1","statement":{"id":"statement","type":"Text","text":"Enunciado","order":0}}""";
    private const string Answer = """{"question":{"id":"q1"},"hasDefects":true,"summary":"Erro de OCR","defects":[]}""";

    private readonly InMemoryAiConsultationRepository _repository = new();
    private readonly FakePromptRepository _prompts = new();
    private readonly InMemoryComplementOrderRepository _orders = new();
    private readonly FakeAiService _ai = new();
    private readonly InMemoryJsonStorage _storage = new();
    private readonly FakeConsultationPublisher _publisher = new();
    private readonly RunAiConsultationCommandHandler _handler;

    public RunAiConsultationCommandHandlerTests()
    {
        _prompts.Add(new AIPrompt(AIPromptNames.ReviewQuestion, PromptText));
        _ai.ResponseJson = Answer;
        _handler = new RunAiConsultationCommandHandler(
            new RunAiConsultationCommandValidator(), _repository, new AIPromptAssembler(_prompts, _orders), _ai, _storage, _publisher,
            NullLogger<RunAiConsultationCommandHandler>.Instance);
    }

    private static RunAiConsultationCommand Command(Guid? id = null, string? category = null) => new(
        id ?? Guid.CreateVersion7(), AiConsultationType.QuestionReview, Input, "publicNotice:abc", "user-1",
        new DateTime(2026, 12, 19, 10, 0, 0, DateTimeKind.Utc), category);

    [Fact]
    public async Task Success_stores_the_record_completes_and_publishes()
    {
        var command = Command();

        await _handler.HandleAsync(command);

        var consultation = _repository.Items[command.ConsultationId];
        Assert.Equal(AiConsultationStatus.Completed, consultation.Status);
        Assert.Equal("gpt-test", consultation.Model);
        Assert.Equal(100, consultation.InputTokens);
        Assert.Equal(25, consultation.OutputTokens);
        Assert.Equal(PromptHash.Compute(PromptText), consultation.PromptHash);
        Assert.Equal("publicNotice:abc", consultation.Reference);
        Assert.Equal(AIPromptNames.ReviewQuestion, consultation.PromptName);

        var key = _storage.BuildJsonKey("ai", "question-review", command.ConsultationId.ToString());
        var record = JsonSerializer.Deserialize<AiConsultationRecord<JsonElement, JsonElement>>(
            _storage.Objects[key], new JsonSerializerOptions(JsonSerializerDefaults.Web))!;
        Assert.Equal(PromptText, record.PromptText);
        Assert.Equal(consultation.PromptHash, record.PromptHash);
        Assert.Equal("q1", record.Input.GetProperty("id").GetString());
        Assert.Equal("Erro de OCR", record.Output.GetProperty("summary").GetString());
        Assert.Equal(Answer, record.RawResponse);
        Assert.Equal(100, record.InputTokens);

        var published = Assert.Single(_publisher.Published);
        Assert.Equal(command.ConsultationId, published.ConsultationId);
        Assert.Equal(AiConsultationOutcome.Completed, published.Status);
        Assert.Null(published.Error);

        Assert.Equal(PromptText, _ai.LastInstructions);
        Assert.Equal(Input, Assert.Single(_ai.Messages.Single()).Content);
    }

    [Theory]
    [InlineData("provider")]
    [InlineData("format")]
    public async Task Provider_and_format_failures_fail_the_consultation_without_throwing(string kind)
    {
        _ai.Error = kind == "provider"
            ? new HttpRequestException("503 Service Unavailable")
            : new AIResponseFormatException("bad", "not json");
        var command = Command();

        await _handler.HandleAsync(command);

        var consultation = _repository.Items[command.ConsultationId];
        var expected = kind == "provider" ? AiConsultationErrors.ProviderError : AiConsultationErrors.InvalidResponse;
        Assert.Equal(AiConsultationStatus.Failed, consultation.Status);
        Assert.Equal(expected, consultation.Error);
        Assert.NotNull(consultation.ErrorDetail);
        var published = Assert.Single(_publisher.Published);
        Assert.Equal(AiConsultationOutcome.Failed, published.Status);
        Assert.Equal(expected, published.Error);
        Assert.Empty(_storage.Objects);
    }

    [Fact]
    public async Task Missing_prompt_fails_with_prompt_not_found_without_calling_the_provider()
    {
        _prompts.Items.Clear();
        var command = Command();

        await _handler.HandleAsync(command);

        var consultation = _repository.Items[command.ConsultationId];
        Assert.Equal(AiConsultationStatus.Failed, consultation.Status);
        Assert.Equal(AiConsultationErrors.PromptNotFound, consultation.Error);
        Assert.Null(consultation.PromptHash);
        Assert.Equal(0, _ai.Calls);
        Assert.Equal(AiConsultationErrors.PromptNotFound, Assert.Single(_publisher.Published).Error);
    }

    [Fact]
    public async Task Redelivered_completed_request_only_republishes()
    {
        var command = Command();
        await _handler.HandleAsync(command);
        var attempts = _repository.Items[command.ConsultationId].Attempts;

        await _handler.HandleAsync(command);

        Assert.Equal(1, _ai.Calls);
        Assert.Equal(attempts, _repository.Items[command.ConsultationId].Attempts);
        Assert.Equal(2, _publisher.Published.Count);
        Assert.All(_publisher.Published, published => Assert.Equal(AiConsultationOutcome.Completed, published.Status));
    }

    [Fact]
    public async Task Redelivered_failed_request_does_nothing()
    {
        _prompts.Items.Clear();
        var command = Command();
        await _handler.HandleAsync(command);
        _prompts.Add(new AIPrompt(AIPromptNames.ReviewQuestion, PromptText));

        await _handler.HandleAsync(command);

        Assert.Equal(0, _ai.Calls);
        Assert.Single(_publisher.Published);
        Assert.Equal(AiConsultationStatus.Failed, _repository.Items[command.ConsultationId].Status);
    }

    [Fact]
    public async Task Redelivered_processing_request_is_resumed_with_one_more_attempt()
    {
        var command = Command();
        var processing = AiConsultation.Start(command.ConsultationId, command.Type, command.Reference,
            AIPromptNames.ReviewQuestion, command.RequestedBy, command.RequestedAt, DateTime.UtcNow);
        _repository.Items[processing.Id] = processing;

        await _handler.HandleAsync(command);

        var consultation = _repository.Items[command.ConsultationId];
        Assert.Equal(2, consultation.Attempts);
        Assert.Equal(AiConsultationStatus.Completed, consultation.Status);
        Assert.Equal(1, _ai.Calls);
        Assert.Single(_publisher.Published);
    }

    [Fact]
    public async Task Storage_failure_keeps_the_consultation_processing_and_throws()
    {
        _storage.FailPuts = true;
        var command = Command();

        await Assert.ThrowsAsync<InvalidOperationException>(() => _handler.HandleAsync(command));

        Assert.Equal(AiConsultationStatus.Processing, _repository.Items[command.ConsultationId].Status);
        Assert.Empty(_publisher.Published);

        // Reprocessing the message from the error queue resumes it.
        _storage.FailPuts = false;
        await _handler.HandleAsync(command);
        Assert.Equal(AiConsultationStatus.Completed, _repository.Items[command.ConsultationId].Status);
        Assert.Equal(2, _repository.Items[command.ConsultationId].Attempts);
    }

    [Fact]
    public async Task Invalid_command_is_rejected()
    {
        await Assert.ThrowsAsync<FluentValidation.ValidationException>(
            () => _handler.HandleAsync(Command(Guid.Empty)));
        Assert.Empty(_repository.Items);
    }

    // ---- Complements (#49) ----

    private AIPrompt AddComplement(string title, string text)
    {
        var complement = AIPrompt.CreateComplement(AIPromptNames.ReviewQuestion, AiConsultationType.QuestionReview, "BarExam",
            title, text, true, "ana", DateTime.UtcNow.AddMinutes(_prompts.Items.Count));
        _prompts.Add(complement);
        return complement;
    }

    private AiConsultationRecord<JsonElement, JsonElement> Record(Guid id)
        => JsonSerializer.Deserialize<AiConsultationRecord<JsonElement, JsonElement>>(
            _storage.Objects[_storage.BuildJsonKey("ai", "question-review", id.ToString())], JsonSerializerOptions.Web)!;

    [Fact]
    public async Task Complements_of_the_category_are_sent_and_recorded_before_the_call()
    {
        var first = AddComplement("First", "first text");
        var second = AddComplement("Second", "second text");
        var command = Command(category: "BarExam");
        var updatesBeforeTheCall = 0;
        _ai.OnCall = () =>
        {
            updatesBeforeTheCall = _repository.Updates;
            Assert.Equal(2, _repository.Items[command.ConsultationId].Complements.Count);
        };

        await _handler.HandleAsync(command);

        var consultation = _repository.Items[command.ConsultationId];
        Assert.Equal(1, updatesBeforeTheCall);
        Assert.Equal(AiConsultationStatus.Completed, consultation.Status);
        Assert.Equal(PromptHash.Compute(PromptText), consultation.PromptHash);
        Assert.Equal([(1, first.Name, "First", first.EffectiveCurrentHash), (2, second.Name, "Second", second.EffectiveCurrentHash)],
            consultation.Complements.Select(item => (item.Position, item.PromptName, item.Title, item.PromptHash)));

        var record = Record(command.ConsultationId);
        Assert.StartsWith(PromptText, _ai.LastInstructions);
        Assert.Contains("second text", _ai.LastInstructions);
        Assert.Equal(_ai.LastInstructions, record.Instructions);
        Assert.Equal(PromptText, record.PromptText);
        Assert.Equal(PromptHash.Compute(PromptText), record.PromptHash);
        Assert.Equal([(first.Name, "First"), (second.Name, "Second")],
            record.Complements.Select(item => (item.PromptName, item.Title)));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("SchoolExam")]
    [InlineData("a category that nobody knows, longer than any column of the database would ever accept")]
    public async Task Other_categories_send_only_the_default(string? category)
    {
        AddComplement("OAB", "areas");
        var command = Command(category: category);

        await _handler.HandleAsync(command);

        Assert.Equal(PromptText, _ai.LastInstructions);
        Assert.Empty(_repository.Items[command.ConsultationId].Complements);
        Assert.Null(Record(command.ConsultationId).Instructions);
        Assert.Empty(Record(command.ConsultationId).Complements);
    }

    [Fact]
    public async Task Complements_do_not_replace_a_missing_default()
    {
        _prompts.Items.Clear();
        AddComplement("OAB", "areas");
        var command = Command(category: "BarExam");

        await _handler.HandleAsync(command);

        Assert.Equal(AiConsultationErrors.PromptNotFound, _repository.Items[command.ConsultationId].Error);
        Assert.Equal(0, _ai.Calls);
    }

    [Fact]
    public async Task A_resumed_consultation_records_the_complements_of_the_new_attempt()
    {
        var complement = AddComplement("OAB", "one");
        var command = Command(category: "BarExam");
        _storage.FailPuts = true;
        await Assert.ThrowsAsync<InvalidOperationException>(() => _handler.HandleAsync(command));

        complement.SaveComplement("OAB 2", "two", "ana", DateTime.UtcNow);
        _storage.FailPuts = false;
        await _handler.HandleAsync(command);

        var used = Assert.Single(_repository.Items[command.ConsultationId].Complements);
        Assert.Equal(("OAB 2", PromptHash.Compute("two")), (used.Title, used.PromptHash));
    }

    [Fact]
    public async Task A_provider_failure_keeps_the_recorded_use()
    {
        AddComplement("OAB", "areas");
        _ai.Error = new HttpRequestException("503");
        var command = Command(category: "BarExam");

        await _handler.HandleAsync(command);

        Assert.Equal(AiConsultationStatus.Failed, _repository.Items[command.ConsultationId].Status);
        Assert.Single(_repository.Items[command.ConsultationId].Complements);
    }

    [Fact]
    public void The_category_comes_from_the_request()
        => Assert.Equal("BarExam", RunAiConsultationCommand.From(new AiConsultationRequested { Category = "BarExam" }).Category);
}

using Estudaki.Commons.Core.AI.Consultations;
using Estudaki.Modules.Ai.Domain.Entities;

namespace Estudaki.Modules.Ai.Tests;

public class AiConsultationTests
{
    private static readonly DateTime Now = new(2026, 12, 19, 12, 0, 0, DateTimeKind.Utc);

    private static AiConsultation NewConsultation() => AiConsultation.Start(
        Guid.CreateVersion7(), AiConsultationType.QuestionReview, "publicNotice:1", "review-question",
        "user-1", Now.AddMinutes(-1), Now);

    [Fact]
    public void Start_creates_a_processing_consultation_with_one_attempt()
    {
        var consultation = NewConsultation();

        Assert.Equal(AiConsultationStatus.Processing, consultation.Status);
        Assert.Equal(1, consultation.Attempts);
        Assert.Equal(Now, consultation.StartedAt);
        Assert.Equal("publicNotice:1", consultation.Reference);
        Assert.False(consultation.IsFinal);
    }

    [Fact]
    public void Start_requires_an_id()
    {
        Assert.Throws<ArgumentException>(() => AiConsultation.Start(
            Guid.Empty, AiConsultationType.QuestionReview, null, "review-question", "user", Now, Now));
    }

    [Fact]
    public void Complete_records_model_tokens_and_duration()
    {
        var consultation = NewConsultation();
        consultation.UsePrompt("abc", []);

        consultation.Complete("gpt-test", 100, 20, 1500, Now.AddSeconds(2));

        Assert.Equal(AiConsultationStatus.Completed, consultation.Status);
        Assert.Equal("gpt-test", consultation.Model);
        Assert.Equal(100, consultation.InputTokens);
        Assert.Equal(20, consultation.OutputTokens);
        Assert.Equal(1500, consultation.DurationMs);
        Assert.Equal("abc", consultation.PromptHash);
        Assert.Equal(Now.AddSeconds(2), consultation.CompletedAt);
        Assert.True(consultation.IsFinal);
    }

    [Fact]
    public void Fail_records_the_code_and_truncates_the_detail()
    {
        var consultation = NewConsultation();

        consultation.Fail(AiConsultationErrors.ProviderError, new string('x', 3000), 10, Now);

        Assert.Equal(AiConsultationStatus.Failed, consultation.Status);
        Assert.Equal("provider_error", consultation.Error);
        Assert.Equal(AiConsultation.ErrorDetailMaxLength, consultation.ErrorDetail!.Length);
        Assert.True(consultation.IsFinal);
    }

    [Fact]
    public void Resume_increments_attempts()
    {
        var consultation = NewConsultation();

        consultation.Resume();

        Assert.Equal(2, consultation.Attempts);
        Assert.Equal(AiConsultationStatus.Processing, consultation.Status);
    }

    [Fact]
    public void Complements_are_numbered_and_replaced_by_the_next_attempt()
    {
        var consultation = NewConsultation();

        consultation.UsePrompt("abc", [new("one", "One", "h1"), new("two", "Two", "h2")]);
        Assert.Equal([(1, "one"), (2, "two")], consultation.Complements.Select(item => (item.Position, item.PromptName)));
        Assert.All(consultation.Complements, item => Assert.Equal(consultation.Id, item.ConsultationId));

        consultation.UsePrompt("def", [new("three", "Three", "h3")]);
        var complement = Assert.Single(consultation.Complements);
        Assert.Equal((1, "three", "Three", "h3"),
            (complement.Position, complement.PromptName, complement.Title, complement.PromptHash));
        Assert.Equal("def", consultation.PromptHash);

        consultation.Complete("m", 1, 1, 1, Now);
        Assert.Throws<InvalidOperationException>(() => consultation.UsePrompt("x", []));
    }

    [Fact]
    public void Final_states_reject_new_transitions()
    {
        var completed = NewConsultation();
        completed.Complete("m", 1, 1, 1, Now);
        var failed = NewConsultation();
        failed.Fail(AiConsultationErrors.InvalidResponse, null, 1, Now);

        Assert.Throws<InvalidOperationException>(() => completed.Complete("m", 1, 1, 1, Now));
        Assert.Throws<InvalidOperationException>(() => completed.Fail("provider_error", null, 1, Now));
        Assert.Throws<InvalidOperationException>(() => completed.Resume());
        Assert.Throws<InvalidOperationException>(() => failed.Complete("m", 1, 1, 1, Now));
        Assert.Throws<InvalidOperationException>(() => failed.Fail("provider_error", null, 1, Now));
    }
}

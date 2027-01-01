using System.Diagnostics;
using System.Reflection;
using System.Text.Json;
using Estudaki.Commons.Core.AI;
using Estudaki.Commons.Core.AI.Consultations;
using Estudaki.Commons.Core.CQRS;
using Estudaki.Commons.Storage.Json;
using Estudaki.Modules.Ai.Application.Interfaces;
using Estudaki.Modules.Ai.Application.Prompts;
using Estudaki.Modules.Ai.Domain.Entities;
using FluentValidation;
using Microsoft.Extensions.Logging;

namespace Estudaki.Modules.Ai.Application.Consultations;

/// <summary>
/// Runs a consultation exactly once per id (research R7):
/// <list type="number">
/// <item>inserts it as <c>Processing</c>; a redelivery finds the row and only republishes
/// (<c>Completed</c>), does nothing (<c>Failed</c>) or resumes (<c>Processing</c>);</item>
/// <item>assembles the default prompt and the complements of the category, and records them before the
/// call, so that a complement in use cannot be deleted (#49);</item>
/// <item>calls the provider, stores the full record in the bucket and only then completes the row;</item>
/// <item>publishes <see cref="AiConsultationCompleted"/>.</item>
/// </list>
/// Final failures (provider, invalid answer, missing prompt) fail the consultation without throwing.
/// A bucket failure throws and leaves it <c>Processing</c>: the message goes to the error queue and
/// reprocessing it resumes the consultation.
/// </summary>
public sealed class RunAiConsultationCommandHandler(
    IValidator<RunAiConsultationCommand> validator,
    IAiConsultationRepository repository,
    AIPromptAssembler assembler,
    IAIService aiService,
    IJsonStorage storage,
    IAiConsultationEventPublisher publisher,
    ILogger<RunAiConsultationCommandHandler> logger) : ICommandHandler<RunAiConsultationCommand>
{
    private static readonly JsonSerializerOptions WebOptions = new(JsonSerializerDefaults.Web);

    private static readonly MethodInfo RunTypedMethod = typeof(RunAiConsultationCommandHandler)
        .GetMethod(nameof(RunTypedAsync), BindingFlags.NonPublic | BindingFlags.Instance)!;

    public async Task HandleAsync(RunAiConsultationCommand command, CancellationToken cancellationToken = default)
    {
        await validator.ValidateAndThrowAsync(command, cancellationToken);

        var stopwatch = Stopwatch.StartNew();
        var promptName = AiConsultationPrompts.PromptName(command.Type);
        var started = AiConsultation.Start(command.ConsultationId, command.Type, command.Reference, promptName,
            command.RequestedBy, command.RequestedAt, DateTime.UtcNow);

        var (created, consultation) = await repository.TryAddAsync(started, cancellationToken);
        if (!created && !await ResumeAsync(consultation, cancellationToken))
            return;

        logger.LogInformation(
            "Running AI consultation {ConsultationId} ({ConsultationType}), attempt {Attempt}.",
            consultation.Id, consultation.Type, consultation.Attempts);

        var prompt = await assembler.AssembleAsync(command.Type, command.Category, cancellationToken);
        if (prompt is null)
        {
            await FailAsync(consultation, AiConsultationErrors.PromptNotFound,
                $"Prompt '{promptName}' is not registered or is inactive.", stopwatch, cancellationToken);
            return;
        }

        consultation.UsePrompt(prompt.DefaultHash,
            [.. prompt.Complements.Select(complement => new UsedComplement(complement.Name, complement.Title, complement.Hash))]);
        await repository.UpdateAsync(consultation, cancellationToken);
        if (prompt.Complements.Count > 0)
            logger.LogInformation("AI consultation {ConsultationId} uses {ComplementCount} complements of {Category}: {ComplementNames}.",
                consultation.Id, prompt.Complements.Count, command.Category, prompt.Complements.Select(complement => complement.Name));

        AIAgentResult<JsonElement> answer;
        try
        {
            answer = await RunAsync(AiConsultationPrompts.OutputType(command.Type), prompt.Instructions, command.Input, cancellationToken);
        }
        catch (AIResponseFormatException ex)
        {
            logger.LogWarning(ex, "AI consultation {ConsultationId} got an invalid answer.", consultation.Id);
            await FailAsync(consultation, AiConsultationErrors.InvalidResponse, ex.Message, stopwatch, cancellationToken);
            return;
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning(ex, "AI provider failed for consultation {ConsultationId}.", consultation.Id);
            await FailAsync(consultation, AiConsultationErrors.ProviderError, $"{ex.GetType().Name}: {ex.Message}",
                stopwatch, cancellationToken);
            return;
        }

        var completedAt = DateTime.UtcNow;
        var record = new AiConsultationRecord<JsonElement, JsonElement>
        {
            ConsultationId = consultation.Id,
            Type = consultation.Type,
            Reference = consultation.Reference,
            PromptName = promptName,
            PromptHash = prompt.DefaultHash,
            PromptText = prompt.DefaultText,
            Instructions = prompt.Complements.Count > 0 ? prompt.Instructions : null,
            Complements = [.. prompt.Complements.Select(complement => new AiConsultationRecordComplement
            {
                PromptName = complement.Name,
                Title = complement.Title,
                PromptHash = complement.Hash
            })],
            Model = answer.ModelId,
            Input = ParseInput(command.Input),
            RawResponse = answer.RawText,
            Output = answer.Result,
            InputTokens = answer.InputTokens,
            OutputTokens = answer.OutputTokens,
            RequestedAt = consultation.RequestedAt,
            StartedAt = consultation.StartedAt,
            CompletedAt = completedAt
        };

        var stored = await storage.PutJsonAsync(record, AiConsultationStorage.Schema,
            AiConsultationStorage.TypeName(consultation.Type), AiConsultationStorage.Id(consultation.Id),
            cancellationToken: cancellationToken);
        if (!stored.Success)
            throw new InvalidOperationException(
                $"Could not store the record of AI consultation {consultation.Id}: {stored.Message}");

        consultation.Complete(answer.ModelId, answer.InputTokens, answer.OutputTokens, stopwatch.ElapsedMilliseconds, completedAt);
        await repository.UpdateAsync(consultation, cancellationToken);

        logger.LogInformation(
            "AI consultation {ConsultationId} ({ConsultationType}) completed on attempt {Attempt}: model {Model}, {InputTokens} input and {OutputTokens} output tokens, {DurationMs} ms.",
            consultation.Id, consultation.Type, consultation.Attempts, consultation.Model, consultation.InputTokens,
            consultation.OutputTokens, consultation.DurationMs);

        await PublishAsync(consultation, cancellationToken);
    }

    /// <summary>Redelivery: returns whether the consultation must run again.</summary>
    private async Task<bool> ResumeAsync(AiConsultation consultation, CancellationToken cancellationToken)
    {
        switch (consultation.Status)
        {
            case AiConsultationStatus.Completed:
                logger.LogInformation(
                    "AI consultation {ConsultationId} was already completed; republishing its completion.", consultation.Id);
                await PublishAsync(consultation, cancellationToken);
                return false;
            case AiConsultationStatus.Failed:
                logger.LogInformation(
                    "AI consultation {ConsultationId} had already failed ({Error}); ignoring the redelivery.",
                    consultation.Id, consultation.Error);
                return false;
            default:
                consultation.Resume();
                await repository.UpdateAsync(consultation, cancellationToken);
                return true;
        }
    }

    private async Task FailAsync(AiConsultation consultation, string error, string detail, Stopwatch stopwatch,
        CancellationToken cancellationToken)
    {
        consultation.Fail(error, detail, stopwatch.ElapsedMilliseconds, DateTime.UtcNow);
        await repository.UpdateAsync(consultation, cancellationToken);

        logger.LogWarning(
            "AI consultation {ConsultationId} ({ConsultationType}) failed on attempt {Attempt} with {Error}: {ErrorDetail}",
            consultation.Id, consultation.Type, consultation.Attempts, error, consultation.ErrorDetail);

        await PublishAsync(consultation, cancellationToken);
    }

    private Task PublishAsync(AiConsultation consultation, CancellationToken cancellationToken)
        => publisher.PublishCompletedAsync(new AiConsultationCompleted
        {
            ConsultationId = consultation.Id,
            Type = consultation.Type,
            Status = consultation.Status == AiConsultationStatus.Completed
                ? AiConsultationOutcome.Completed
                : AiConsultationOutcome.Failed,
            Error = consultation.Error,
            CompletedAt = consultation.CompletedAt ?? DateTime.UtcNow
        }, cancellationToken);

    /// <summary>Runs the agent with the output type of the consultation and returns the answer as JSON.</summary>
    private Task<AIAgentResult<JsonElement>> RunAsync(Type outputType, string prompt, string input,
        CancellationToken cancellationToken)
        => (Task<AIAgentResult<JsonElement>>)RunTypedMethod.MakeGenericMethod(outputType)
            .Invoke(this, [prompt, input, cancellationToken])!;

    private async Task<AIAgentResult<JsonElement>> RunTypedAsync<TOutput>(string prompt, string input,
        CancellationToken cancellationToken) where TOutput : class
    {
        var answer = await aiService.RunAgentWithUsageAsync<TOutput>(
            prompt, [AIChatMessage.FromUser(input)], cancellationToken);

        return new AIAgentResult<JsonElement>(
            JsonSerializer.SerializeToElement(answer.Result, WebOptions),
            answer.RawText, answer.ModelId, answer.InputTokens, answer.OutputTokens);
    }

    private static JsonElement ParseInput(string input)
    {
        try
        {
            using var document = JsonDocument.Parse(input);
            return document.RootElement.Clone();
        }
        catch (JsonException)
        {
            // Not JSON: keep it as text, the record must still hold exactly what was sent.
            return JsonSerializer.SerializeToElement(input);
        }
    }
}

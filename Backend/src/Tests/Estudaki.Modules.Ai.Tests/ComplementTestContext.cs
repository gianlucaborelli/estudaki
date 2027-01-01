using Estudaki.Commons.Core.AI.Consultations;
using Estudaki.Modules.Ai.Application.Prompts;
using Estudaki.Modules.Ai.Application.Prompts.Complements;
using Estudaki.Modules.Ai.Domain.Entities;
using Estudaki.Modules.Ai.Tests.Fakes;
using Microsoft.Extensions.Logging.Abstractions;

namespace Estudaki.Modules.Ai.Tests;

/// <summary>The handlers of the complements (#49) over the same in-memory repositories.</summary>
public sealed class ComplementTestContext
{
    public const string Default = "review-question";
    public const string By = "bia@example.com";
    private static readonly DateTime Now = new(2027, 1, 1, 10, 0, 0, DateTimeKind.Utc);

    public FakePromptRepository Prompts { get; } = new();
    public InMemoryComplementOrderRepository Orders { get; } = new();
    public InMemoryAiConsultationRepository Consultations { get; } = new();

    public AIPrompt Add(string title, string text = "text", string category = "BarExam", bool active = true)
    {
        var complement = AIPrompt.CreateComplement(Default, AiConsultationType.QuestionReview, category, title, text,
            active, "ana@example.com", Now.AddMinutes(Prompts.Items.Count));
        Prompts.Add(complement);
        return complement;
    }

    public void Use(AIPrompt complement, long times = 1)
        => Consultations.ComplementCountsByHash[complement.Name] = new() { [complement.EffectiveCurrentHash] = times };

    public Task<AIPromptComplementResult> Create(string? title = "OAB", string? content = "text", string? category = "BarExam",
        bool? active = true, string? prompt = Default)
        => new CreateAIPromptComplementCommandHandler(new CreateAIPromptComplementCommandValidator(), Prompts,
                NullLogger<CreateAIPromptComplementCommandHandler>.Instance)
            .HandleAsync(new CreateAIPromptComplementCommand(prompt, category, title, content, active, By));

    public Task<SaveAIPromptResult> Save(string name, string? title, string? content, long? expectedRevision = 1)
        => new SaveAIPromptComplementCommandHandler(new SaveAIPromptComplementCommandValidator(), Prompts, Consultations,
                NullLogger<SaveAIPromptComplementCommandHandler>.Instance)
            .HandleAsync(new SaveAIPromptComplementCommand(name, title, content, expectedRevision, By));

    public Task<AIPromptComplementResult> SetActive(string name, bool? active, long? expectedRevision = 1)
        => new SetAIPromptComplementActiveCommandHandler(new SetAIPromptComplementActiveCommandValidator(), Prompts, Consultations,
                NullLogger<SetAIPromptComplementActiveCommandHandler>.Instance)
            .HandleAsync(new SetAIPromptComplementActiveCommand(name, active, expectedRevision));

    public async Task<string?> Delete(string name, long? expectedRevision = 1)
        => (await new DeleteAIPromptComplementCommandHandler(new DeleteAIPromptComplementCommandValidator(), Prompts, Consultations,
                NullLogger<DeleteAIPromptComplementCommandHandler>.Instance)
            .HandleAsync(new DeleteAIPromptComplementCommand(name, expectedRevision))).Error;

    public Task<ReorderAIPromptComplementsResult> Reorder(IReadOnlyList<string>? names, long? expectedRevision = 0,
        string? category = "BarExam", string? prompt = Default)
        => new ReorderAIPromptComplementsCommandHandler(new ReorderAIPromptComplementsCommandValidator(), Prompts, Orders,
                NullLogger<ReorderAIPromptComplementsCommandHandler>.Instance)
            .HandleAsync(new ReorderAIPromptComplementsCommand(prompt, category, names, expectedRevision));

    public Task<IReadOnlyList<AIPromptComplementCategoryDto>?> List(string prompt = Default)
        => new GetAIPromptComplementsQueryHandler(Prompts, Orders).HandleAsync(new GetAIPromptComplementsQuery(prompt));

    public Task<PreviewAIPromptResult> Preview(string? category = "BarExam", string? prompt = Default)
        => new PreviewAIPromptQueryHandler(new PreviewAIPromptQueryValidator(), new AIPromptAssembler(Prompts, Orders))
            .HandleAsync(new PreviewAIPromptQuery(prompt, category));

    public Task<RevertAIPromptResult> Revert(string name, string hash, long expectedRevision)
        => new RevertAIPromptCommandHandler(new RevertAIPromptCommandValidator(), Prompts, Consultations,
                NullLogger<RevertAIPromptCommandHandler>.Instance)
            .HandleAsync(new RevertAIPromptCommand(name, hash, expectedRevision, By));
}

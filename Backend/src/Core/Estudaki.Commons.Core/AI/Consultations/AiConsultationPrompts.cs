using Estudaki.Commons.Core.AI.Prompts;

namespace Estudaki.Commons.Core.AI.Consultations;

/// <summary>Prompt and structured output used by each consultation type.</summary>
public static class AiConsultationPrompts
{
    /// <summary>The prompts used by the code: one per consultation type (#42).</summary>
    public static IReadOnlyList<(string PromptName, AiConsultationType Type)> KnownPrompts { get; } =
        [.. Enum.GetValues<AiConsultationType>().Select(type => (PromptName(type), type))];

    public static bool IsKnown(string promptName) => KnownPrompts.Any(known => known.PromptName == promptName);

    public static string PromptName(AiConsultationType type) => type switch
    {
        AiConsultationType.QuestionReview => AIPromptNames.ReviewQuestion,
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, "Unknown AI consultation type.")
    };

    public static Type OutputType(AiConsultationType type) => type switch
    {
        AiConsultationType.QuestionReview => typeof(QuestionReview.QuestionReview),
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, "Unknown AI consultation type.")
    };
}

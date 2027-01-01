using Estudaki.Commons.Core.AI.Consultations;

namespace Estudaki.Modules.Ai.Domain.Entities;

/// <summary>
/// What makes an <see cref="AIPrompt"/> a complement: extra guidance sent after the default prompt of a
/// consultation type, only for one category (#49). The type and the category never change.
/// </summary>
public sealed class AIPromptComplement
{
    public const int MaxTitleLength = 100;

    public AiConsultationType ConsultationType { get; private set; }
    public string Category { get; private set; } = string.Empty;

    /// <summary>Label for people; never sent to the AI.</summary>
    public string Title { get; private set; } = string.Empty;

    private AIPromptComplement() { }

    internal static AIPromptComplement Create(AiConsultationType type, string category, string title)
    {
        if (!AiConsultationPrompts.Categories(type).Contains(category))
            throw new ArgumentException("Exam category is invalid.", nameof(category));

        return new AIPromptComplement { ConsultationType = type, Category = category, Title = NormalizeTitle(title) };
    }

    internal AIPromptComplement WithTitle(string title) => Create(ConsultationType, Category, title);

    private static string NormalizeTitle(string title)
    {
        if (string.IsNullOrWhiteSpace(title))
            throw new ArgumentException("Complement title is required.", nameof(title));

        title = title.Trim();
        return title.Length <= MaxTitleLength
            ? title
            : throw new ArgumentException($"Complement title must be at most {MaxTitleLength} characters long.", nameof(title));
    }
}

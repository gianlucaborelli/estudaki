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

    /// <summary>
    /// Categories that can have complementary prompts (#49). For question reviews they are the exam
    /// categories, which belong to the Questions module: a test there keeps both lists equal.
    /// </summary>
    public static IReadOnlyList<string> Categories(AiConsultationType type) => type switch
    {
        AiConsultationType.QuestionReview => QuestionReviewCategories,
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, "Unknown AI consultation type.")
    };

    /// <summary>
    /// What the AI is told before the complements: where they override the default prompt and what
    /// still holds. It does not depend on the registered texts (#49, FR-015).
    /// </summary>
    public static string ComplementRule(AiConsultationType type) => type switch
    {
        AiConsultationType.QuestionReview => QuestionReviewComplementRule,
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, "Unknown AI consultation type.")
    };

    private static readonly IReadOnlyList<string> QuestionReviewCategories =
        ["UniversityEntranceExam", "PublicServiceExam", "BarExam", "NationalExam", "SchoolExam"];

    /// <remarks>The line breaks do not depend on how the source file was checked out.</remarks>
    private static readonly string QuestionReviewComplementRule =
        """
        Os complementos abaixo valem para a categoria de prova desta questão.

        Na escolha de `MainArea` e `SubAreas`, eles prevalecem sobre qualquer instrução anterior, inclusive:

        - a quantidade mínima de três `SubAreas`;
        - a regra de não remover nem renomear as `SubAreas` existentes.

        Continuam valendo, sem exceção, estas regras do prompt principal:

        - o limite de 120 caracteres por nome de área ou subárea;
        - as recusas registradas em `ReviewNotes`;
        - todas as regras de estrutura e formatação do texto;
        - o formato da resposta.
        """.ReplaceLineEndings("\n");

    public static Type OutputType(AiConsultationType type) => type switch
    {
        AiConsultationType.QuestionReview => typeof(QuestionReview.QuestionReview),
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, "Unknown AI consultation type.")
    };
}

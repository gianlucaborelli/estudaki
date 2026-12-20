namespace Estudaki.Commons.Core.AI.Consultations;

/// <summary>
/// Where the record of a consultation is stored: <c>{Root}/ai/{type-name}/{consultationId}/default.json</c>.
/// </summary>
public static class AiConsultationStorage
{
    public const string Schema = "ai";

    /// <summary>Type segment of the key (e.g. <c>question-review</c>).</summary>
    public static string TypeName(AiConsultationType type) => type switch
    {
        AiConsultationType.QuestionReview => "question-review",
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, "Unknown AI consultation type.")
    };

    /// <summary>Id segment of the key.</summary>
    public static string Id(Guid consultationId) => consultationId.ToString("D");
}

using System.Text.Json.Serialization;

namespace Estudaki.Commons.Core.AI.Consultations.QuestionReview;

/// <summary>
/// Question sent to the AI for review. Only text goes: every image is replaced by the
/// <see cref="ReviewContent.ImageMarker"/>. Each content has a stable id so the answer can be
/// compared field by field.
/// </summary>
public class ReviewQuestionInput
{
    public string Id { get; set; } = string.Empty;

    public string MainArea { get; set; } = string.Empty;

    public List<string> SubAreas { get; set; } = [];

    public ReviewContent Statement { get; set; } = new();

    /// <summary>One per support text; the id is <c>support:{supportId}</c>.</summary>
    public List<ReviewContent> QuestionSupports { get; set; } = [];

    public List<ReviewAlternative> Alternatives { get; set; } = [];

    /// <summary>
    /// Suggestions rejected before with a note (e.g. "the original booklet has this error"): the AI
    /// must not suggest them again, and an exact repetition is hidden from the review.
    /// </summary>
    public List<ReviewNote> ReviewNotes { get; set; } = [];
}

/// <summary>A change rejected with a note in an earlier review. Texts are normalized, with image markers.</summary>
public class ReviewNote
{
    /// <summary>Content id (<c>statement</c>, <c>support:{id}</c>, <c>alternative:{letter}</c>), <c>mainArea</c> or <c>subAreas</c>.</summary>
    public string Field { get; set; } = string.Empty;

    /// <summary>Text the suggestion removed.</summary>
    public string Removed { get; set; } = string.Empty;

    /// <summary>Text the suggestion inserted.</summary>
    public string Inserted { get; set; } = string.Empty;

    /// <summary>A few tokens of the original text right before the change.</summary>
    public string ContextBefore { get; set; } = string.Empty;

    /// <summary>A few tokens of the original text right after the change.</summary>
    public string ContextAfter { get; set; } = string.Empty;

    /// <summary>Why the change must not be made.</summary>
    public string Note { get; set; } = string.Empty;
}

[JsonConverter(typeof(JsonStringEnumConverter<ReviewContentType>))]
public enum ReviewContentType
{
    Text,
    Image
}

/// <summary>A piece of text of the question (statement, support text or alternative).</summary>
public class ReviewContent
{
    /// <summary>Marker that replaces each image in <see cref="Text"/>.</summary>
    public const string ImageMarker = "[imagem]";

    public const string StatementId = "statement";
    public const string SupportPrefix = "support:";
    public const string AlternativePrefix = "alternative:";

    public static string SupportId(string supportId) => SupportPrefix + supportId;
    public static string AlternativeId(string? letter) => AlternativePrefix + letter;

    /// <summary><c>statement</c>, <c>support:{id}</c> or <c>alternative:{letter}</c>.</summary>
    public string Id { get; set; } = string.Empty;

    /// <summary><see cref="ReviewContentType.Image"/> when the field is only an image.</summary>
    public ReviewContentType Type { get; set; } = ReviewContentType.Text;

    /// <summary>HTML with every <c>&lt;img&gt;</c> replaced by <see cref="ImageMarker"/>.</summary>
    public string Text { get; set; } = string.Empty;

    public int Order { get; set; }
}

/// <summary>An alternative. <see cref="Letter"/> and <see cref="IsCorrect"/> are context only: changes to them are discarded.</summary>
public class ReviewAlternative : ReviewContent
{
    public string? Letter { get; set; }

    public bool IsCorrect { get; set; }
}

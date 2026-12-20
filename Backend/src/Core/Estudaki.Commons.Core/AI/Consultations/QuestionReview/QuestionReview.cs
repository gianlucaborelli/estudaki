namespace Estudaki.Commons.Core.AI.Consultations.QuestionReview;

/// <summary>
/// Structured answer of the <c>review-question</c> prompt: the corrected question, whether defects
/// were found, a summary and the defects.
/// </summary>
public class QuestionReview
{
    /// <summary>The question as corrected by the AI (same shape and ids as the input).</summary>
    public ReviewQuestionInput Question { get; set; } = new();

    public bool HasDefects { get; set; }

    public string Summary { get; set; } = string.Empty;

    public List<QuestionDefect> Defects { get; set; } = [];
}

/// <summary>A defect pointed out by the AI.</summary>
public class QuestionDefect
{
    /// <summary>Category (e.g. "Erro de OCR"); domain content, kept as written by the AI.</summary>
    public string Type { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    /// <summary>Severity (e.g. "Baixa", "Média", "Alta").</summary>
    public string Severity { get; set; } = string.Empty;
}

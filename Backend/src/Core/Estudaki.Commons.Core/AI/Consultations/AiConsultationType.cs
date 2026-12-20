namespace Estudaki.Commons.Core.AI.Consultations;

/// <summary>Kind of AI consultation. Each type has its own prompt, input and output contract.</summary>
public enum AiConsultationType
{
    QuestionReview
}

/// <summary>Final outcome of an AI consultation, sent back in <see cref="AiConsultationCompleted"/>.</summary>
public enum AiConsultationOutcome
{
    Completed,
    Failed
}

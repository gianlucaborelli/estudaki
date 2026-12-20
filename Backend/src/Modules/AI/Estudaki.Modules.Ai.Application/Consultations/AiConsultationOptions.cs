namespace Estudaki.Modules.Ai.Application.Consultations;

/// <summary>Settings of the AI consultation worker (section <c>Ai:Consultations</c>).</summary>
public sealed class AiConsultationOptions
{
    public const string SectionName = "Ai:Consultations";

    /// <summary>Maximum number of consultations sent to the provider at the same time. Default: 20.</summary>
    public int MaxConcurrency { get; set; } = 20;
}

using Estudaki.Commons.Core.AI.Consultations;

namespace Estudaki.Modules.Ai.Application.Usage;

/// <summary>Usage filter: UTC interval [start, end) plus optional exact-match filters.</summary>
public sealed record AiUsageFilter(
    DateTime StartUtc,
    DateTime EndUtc,
    AiConsultationType? Type = null,
    string? Model = null,
    string? Reference = null);

/// <summary>
/// Token usage of a period. <see cref="Consultations"/> and the tokens count only completed
/// consultations; <see cref="Failed"/> is reported apart.
/// </summary>
public sealed record AiUsageReport(
    int Consultations,
    int Failed,
    long InputTokens,
    long OutputTokens,
    IReadOnlyList<AiUsageByDay> ByDay,
    IReadOnlyList<AiUsageByModel> ByModel,
    IReadOnlyList<string> Models)
{
    /// <summary>Totals and the per-model breakdown, derived from the per-day rows.</summary>
    public static AiUsageReport FromDays(IReadOnlyList<AiUsageByDay> byDay, int failed, IReadOnlyList<string> models)
    {
        var byModel = byDay
            .GroupBy(row => row.Model)
            .Select(group => new AiUsageByModel(group.Key, group.Sum(row => row.Consultations),
                group.Sum(row => row.InputTokens), group.Sum(row => row.OutputTokens)))
            .OrderByDescending(row => row.Consultations)
            .ThenBy(row => row.Model, StringComparer.Ordinal)
            .ToList();

        return new AiUsageReport(
            byDay.Sum(row => row.Consultations),
            failed,
            byDay.Sum(row => row.InputTokens),
            byDay.Sum(row => row.OutputTokens),
            byDay,
            byModel,
            models);
    }
}

/// <summary>Usage of one local day (America/Sao_Paulo) and model.</summary>
public sealed record AiUsageByDay(DateOnly Date, string? Model, int Consultations, long InputTokens, long OutputTokens);

public sealed record AiUsageByModel(string? Model, int Consultations, long InputTokens, long OutputTokens);

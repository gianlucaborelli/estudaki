using Estudaki.Commons.Core.AI.Consultations;
using Estudaki.Commons.Core.CQRS;
using Estudaki.Modules.Ai.Application.Interfaces;

namespace Estudaki.Modules.Ai.Application.Usage;

/// <summary>
/// Token usage of a period of local dates (inclusive), optionally by type, model and reference.
/// Returns null when the period is missing, inverted or longer than <see cref="AiUsageCalendar.MaxDays"/> days.
/// </summary>
public sealed record GetAiUsageQuery(
    DateOnly? From,
    DateOnly? To,
    AiConsultationType? Type = null,
    string? Model = null,
    string? Reference = null) : IQuery<AiUsageReport?>;

public sealed class GetAiUsageQueryHandler(IAiConsultationRepository consultations)
    : IQueryHandler<GetAiUsageQuery, AiUsageReport?>
{
    public async Task<AiUsageReport?> HandleAsync(GetAiUsageQuery query, CancellationToken cancellationToken = default)
    {
        if (!AiUsageCalendar.TryCreateRange(query.From, query.To, out var startUtc, out var endUtc))
            return null;

        var filter = new AiUsageFilter(startUtc, endUtc, query.Type, Blank(query.Model), Blank(query.Reference));
        return await consultations.GetUsageAsync(filter, cancellationToken);
    }

    private static string? Blank(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}

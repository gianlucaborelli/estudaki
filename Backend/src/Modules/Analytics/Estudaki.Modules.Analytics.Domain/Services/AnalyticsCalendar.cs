using Estudaki.Modules.Analytics.Domain.ReadModels;

namespace Estudaki.Modules.Analytics.Domain.Services;

/// <summary>
/// Os relatórios contam dias no horário de Brasília: as datas do Backoffice são locais e os
/// eventos são gravados em UTC.
/// </summary>
public static class AnalyticsCalendar
{
    public const string TimeZoneId = "America/Sao_Paulo";
    private const int MinYear = 2000;
    private const int MaxYear = 2100;

    public static TimeZoneInfo TimeZone { get; } = TimeZoneInfo.FindSystemTimeZoneById(TimeZoneId);

    /// <summary>Converte um período de datas locais (inclusivo) em um intervalo UTC [início, fim).</summary>
    public static bool TryCreateRange(DateOnly? from, DateOnly? to, out AnalyticsRange range)
    {
        range = default!;
        if (!IsSupported(from) || !IsSupported(to) || (from > to))
            return false;

        var start = from is { } fromDate
            ? ToUtc(fromDate)
            : DateTime.SpecifyKind(DateTime.MinValue, DateTimeKind.Utc);
        var end = to is { } toDate
            ? ToUtc(toDate.AddDays(1))
            : DateTime.SpecifyKind(DateTime.MaxValue, DateTimeKind.Utc);

        range = new AnalyticsRange(start, end, from.HasValue);
        return true;
    }

    public static DateOnly LocalDate(DateTime utc)
        => DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), TimeZone));

    private static DateTime ToUtc(DateOnly localDate)
        => TimeZoneInfo.ConvertTimeToUtc(localDate.ToDateTime(TimeOnly.MinValue, DateTimeKind.Unspecified), TimeZone);

    private static bool IsSupported(DateOnly? date)
        => date is null || (date.Value.Year >= MinYear && date.Value.Year <= MaxYear);
}

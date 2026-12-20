namespace Estudaki.Modules.Ai.Application.Usage;

/// <summary>
/// Usage is reported in local days (Brasília time), while consultations are stored in UTC.
/// Same rule as the Analytics calendar, kept here because modules cannot reference each other.
/// </summary>
public static class AiUsageCalendar
{
    public const string TimeZoneId = "America/Sao_Paulo";
    public const int MaxDays = 366;

    public static TimeZoneInfo TimeZone { get; } = TimeZoneInfo.FindSystemTimeZoneById(TimeZoneId);

    /// <summary>
    /// Converts an inclusive period of local dates into the UTC interval [start, end).
    /// Both dates are required, <paramref name="from"/> must not be after <paramref name="to"/> and
    /// the period must have at most <see cref="MaxDays"/> days.
    /// </summary>
    public static bool TryCreateRange(DateOnly? from, DateOnly? to, out DateTime startUtc, out DateTime endUtc)
    {
        startUtc = endUtc = default;
        if (from is not { } fromDate || to is not { } toDate || fromDate > toDate)
            return false;
        if (toDate.DayNumber - fromDate.DayNumber + 1 > MaxDays)
            return false;

        startUtc = ToUtc(fromDate);
        endUtc = ToUtc(toDate.AddDays(1));
        return true;
    }

    public static DateOnly LocalDate(DateTime utc)
        => DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), TimeZone));

    private static DateTime ToUtc(DateOnly localDate)
        => TimeZoneInfo.ConvertTimeToUtc(localDate.ToDateTime(TimeOnly.MinValue, DateTimeKind.Unspecified), TimeZone);
}

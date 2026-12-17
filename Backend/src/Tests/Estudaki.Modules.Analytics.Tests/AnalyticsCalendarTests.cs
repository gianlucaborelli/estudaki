using Estudaki.Modules.Analytics.Domain.Services;
using Xunit;

namespace Estudaki.Modules.Analytics.Tests;

public class AnalyticsCalendarTests
{
    [Fact]
    public void SingleDayCoversTheWholeDayInBrasilia()
    {
        Assert.True(AnalyticsCalendar.TryCreateRange(new DateOnly(2026, 12, 17), new DateOnly(2026, 12, 17), out var range));

        Assert.Equal(new DateTime(2026, 12, 17, 3, 0, 0, DateTimeKind.Utc), range.StartUtc);
        Assert.Equal(new DateTime(2026, 12, 18, 3, 0, 0, DateTimeKind.Utc), range.EndUtc);
        Assert.Equal(DateTimeKind.Utc, range.StartUtc.Kind);
        Assert.True(range.HasStart);
    }

    [Fact]
    public void LateEveningInBrasiliaBelongsToTheSameDay()
    {
        AnalyticsCalendar.TryCreateRange(new DateOnly(2026, 12, 17), new DateOnly(2026, 12, 17), out var range);
        var lateEvening = new DateTime(2026, 12, 18, 1, 30, 0, DateTimeKind.Utc); // 22h30 em Brasília

        Assert.InRange(lateEvening, range.StartUtc, range.EndUtc.AddTicks(-1));
        Assert.Equal(new DateOnly(2026, 12, 17), AnalyticsCalendar.LocalDate(lateEvening));
    }

    [Fact]
    public void OpenRangeHasNoStart()
    {
        Assert.True(AnalyticsCalendar.TryCreateRange(null, null, out var range));

        Assert.False(range.HasStart);
        Assert.Equal(DateTimeKind.Utc, range.StartUtc.Kind);
        Assert.True(range.EndUtc > DateTime.UtcNow.AddYears(50));
    }

    [Fact]
    public void RejectsInvertedRange()
        => Assert.False(AnalyticsCalendar.TryCreateRange(new DateOnly(2026, 12, 18), new DateOnly(2026, 12, 17), out _));

    [Theory]
    [InlineData(9999, 12, 31)]
    [InlineData(1, 1, 1)]
    public void RejectsDatesOutsideTheSupportedYears(int year, int month, int day)
    {
        var date = new DateOnly(year, month, day);
        Assert.False(AnalyticsCalendar.TryCreateRange(null, date, out _));
        Assert.False(AnalyticsCalendar.TryCreateRange(date, null, out _));
    }
}

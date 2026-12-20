using Estudaki.Commons.Core.AI.Consultations;
using Estudaki.Modules.Ai.Application.Usage;
using Estudaki.Modules.Ai.Tests.Fakes;

namespace Estudaki.Modules.Ai.Tests;

public class AiUsageTests
{
    [Fact]
    public void Local_dates_become_an_inclusive_utc_interval_in_brasilia_time()
    {
        Assert.True(AiUsageCalendar.TryCreateRange(new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 31), out var start, out var end));

        Assert.Equal(new DateTime(2026, 12, 1, 3, 0, 0, DateTimeKind.Utc), start);
        Assert.Equal(new DateTime(2027, 1, 1, 3, 0, 0, DateTimeKind.Utc), end);
    }

    [Fact]
    public void The_local_day_ends_at_three_in_the_morning_utc()
    {
        Assert.Equal(new DateOnly(2026, 12, 19), AiUsageCalendar.LocalDate(new DateTime(2026, 12, 20, 2, 59, 59, DateTimeKind.Utc)));
        Assert.Equal(new DateOnly(2026, 12, 20), AiUsageCalendar.LocalDate(new DateTime(2026, 12, 20, 3, 0, 0, DateTimeKind.Utc)));
    }

    [Theory]
    [InlineData(null, "2026-12-31")]
    [InlineData("2026-12-01", null)]
    [InlineData("2026-12-31", "2026-12-01")]
    [InlineData("2025-01-01", "2026-01-02")]
    public void Missing_inverted_or_too_long_periods_are_invalid(string? from, string? to)
    {
        Assert.False(AiUsageCalendar.TryCreateRange(Parse(from), Parse(to), out _, out _));
    }

    [Fact]
    public void A_period_of_exactly_366_days_is_valid()
    {
        Assert.True(AiUsageCalendar.TryCreateRange(new DateOnly(2027, 1, 1), new DateOnly(2028, 1, 1), out _, out _));
        Assert.True(AiUsageCalendar.TryCreateRange(new DateOnly(2026, 12, 19), new DateOnly(2026, 12, 19), out _, out _));
    }

    [Fact]
    public async Task Handler_passes_the_period_and_filters_and_rejects_invalid_periods()
    {
        var repository = new InMemoryAiConsultationRepository();
        var handler = new GetAiUsageQueryHandler(repository);

        Assert.Null(await handler.HandleAsync(new GetAiUsageQuery(new DateOnly(2026, 12, 2), new DateOnly(2026, 12, 1))));
        Assert.Empty(repository.UsageFilters);

        var report = await handler.HandleAsync(new GetAiUsageQuery(new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 1),
            AiConsultationType.QuestionReview, " gpt-x ", "  "));

        Assert.Same(repository.UsageReport, report);
        var filter = Assert.Single(repository.UsageFilters);
        Assert.Equal(new DateTime(2026, 12, 1, 3, 0, 0, DateTimeKind.Utc), filter.StartUtc);
        Assert.Equal(new DateTime(2026, 12, 2, 3, 0, 0, DateTimeKind.Utc), filter.EndUtc);
        Assert.Equal(AiConsultationType.QuestionReview, filter.Type);
        Assert.Equal("gpt-x", filter.Model);
        Assert.Null(filter.Reference);
    }

    [Fact]
    public void Totals_and_per_model_rows_come_from_the_per_day_rows_with_failed_apart()
    {
        var byDay = new List<AiUsageByDay>
        {
            new(new DateOnly(2026, 12, 18), "gpt-a", 2, 100, 40),
            new(new DateOnly(2026, 12, 18), "gpt-b", 1, 50, 10),
            new(new DateOnly(2026, 12, 19), "gpt-a", 3, 300, 90)
        };

        var report = AiUsageReport.FromDays(byDay, failed: 4, models: ["gpt-a", "gpt-b"]);

        Assert.Equal(6, report.Consultations);
        Assert.Equal(4, report.Failed);
        Assert.Equal(450, report.InputTokens);
        Assert.Equal(140, report.OutputTokens);
        Assert.Equal(new AiUsageByModel("gpt-a", 5, 400, 130), report.ByModel[0]);
        Assert.Equal(new AiUsageByModel("gpt-b", 1, 50, 10), report.ByModel[1]);
        Assert.Equal(["gpt-a", "gpt-b"], report.Models);
    }

    private static DateOnly? Parse(string? value) => value is null ? null : DateOnly.Parse(value);
}

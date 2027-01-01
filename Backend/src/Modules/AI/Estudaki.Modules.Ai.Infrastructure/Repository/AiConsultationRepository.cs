using Estudaki.Modules.Ai.Application.Interfaces;
using Estudaki.Modules.Ai.Application.Usage;
using Estudaki.Modules.Ai.Domain.Entities;
using Estudaki.Modules.Ai.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Estudaki.Modules.Ai.Infrastructure.Repository;

public class AiConsultationRepository(AiDbContext context) : IAiConsultationRepository
{
    private const string UniqueViolation = "23505";

    public async Task<(bool Created, AiConsultation Consultation)> TryAddAsync(
        AiConsultation consultation,
        CancellationToken cancellationToken = default)
    {
        var existing = await GetAsync(consultation.Id, cancellationToken);
        if (existing is not null)
            return (false, existing);

        context.Consultations.Add(consultation);
        try
        {
            await context.SaveChangesAsync(cancellationToken);
            return (true, consultation);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: UniqueViolation })
        {
            // Another delivery of the same request inserted it first.
            context.Entry(consultation).State = EntityState.Detached;
            var winner = await GetAsync(consultation.Id, cancellationToken)
                ?? throw new InvalidOperationException($"AI consultation {consultation.Id} vanished after a key conflict.", ex);
            return (false, winner);
        }
    }

    public async Task UpdateAsync(AiConsultation consultation, CancellationToken cancellationToken = default)
    {
        if (context.Entry(consultation).State == EntityState.Detached)
            context.Consultations.Update(consultation);
        await context.SaveChangesAsync(cancellationToken);
    }

    public Task<AiConsultation?> GetAsync(Guid id, CancellationToken cancellationToken = default)
        => context.Consultations.Include(consultation => consultation.Complements.OrderBy(complement => complement.Position))
            .FirstOrDefaultAsync(consultation => consultation.Id == id, cancellationToken);

    public async Task<IReadOnlyDictionary<string, long>> CountByPromptHashAsync(
        string promptName, CancellationToken cancellationToken = default)
        => await context.Consultations.AsNoTracking()
            .Where(consultation => consultation.PromptName == promptName && consultation.PromptHash != null)
            .GroupBy(consultation => consultation.PromptHash!)
            .Select(group => new { Hash = group.Key, Count = group.LongCount() })
            .ToDictionaryAsync(group => group.Hash, group => group.Count, cancellationToken);

    /// <remarks>A complement appears once per consultation, so counting the rows counts the consultations.</remarks>
    public async Task<IReadOnlyDictionary<string, long>> CountComplementByPromptHashAsync(
        string promptName, CancellationToken cancellationToken = default)
        => await context.ConsultationComplements.AsNoTracking()
            .Where(complement => complement.PromptName == promptName)
            .GroupBy(complement => complement.PromptHash)
            .Select(group => new { Hash = group.Key, Count = group.LongCount() })
            .ToDictionaryAsync(group => group.Hash, group => group.Count, cancellationToken);

    public async Task<AiUsageReport> GetUsageAsync(AiUsageFilter filter, CancellationToken cancellationToken = default)
    {
        var period = context.Consultations.AsNoTracking()
            .Where(consultation => consultation.RequestedAt >= filter.StartUtc && consultation.RequestedAt < filter.EndUtc);
        if (filter.Type is { } type)
            period = period.Where(consultation => consultation.Type == type);
        if (!string.IsNullOrWhiteSpace(filter.Reference))
            period = period.Where(consultation => consultation.Reference == filter.Reference);

        var models = await period
            .Where(consultation => consultation.Model != null)
            .Select(consultation => consultation.Model!)
            .Distinct()
            .OrderBy(model => model)
            .ToListAsync(cancellationToken);

        var filtered = string.IsNullOrWhiteSpace(filter.Model)
            ? period
            : period.Where(consultation => consultation.Model == filter.Model);

        var failed = await filtered.CountAsync(
            consultation => consultation.Status == AiConsultationStatus.Failed, cancellationToken);
        var completed = filtered.Where(consultation => consultation.Status == AiConsultationStatus.Completed);

        var byDayRows = await completed
            .GroupBy(consultation => new
            {
                Date = TimeZoneInfo.ConvertTimeBySystemTimeZoneId(consultation.RequestedAt, AiUsageCalendar.TimeZoneId).Date,
                consultation.Model
            })
            .Select(group => new
            {
                group.Key.Date,
                group.Key.Model,
                Consultations = group.Count(),
                InputTokens = group.Sum(consultation => consultation.InputTokens ?? 0),
                OutputTokens = group.Sum(consultation => consultation.OutputTokens ?? 0)
            })
            .ToListAsync(cancellationToken);

        var byDay = byDayRows
            .Select(row => new AiUsageByDay(DateOnly.FromDateTime(row.Date), row.Model, row.Consultations,
                row.InputTokens, row.OutputTokens))
            .OrderBy(row => row.Date)
            .ThenBy(row => row.Model)
            .ToList();

        return Application.Usage.AiUsageReport.FromDays(byDay, failed, models);
    }

}

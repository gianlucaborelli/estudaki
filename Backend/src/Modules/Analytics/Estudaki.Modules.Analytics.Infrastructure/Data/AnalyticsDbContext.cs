using Estudaki.Commons.Core.Data.Context;
using Estudaki.Modules.Analytics.Domain.Entities;
using Estudaki.Modules.Analytics.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Estudaki.Modules.Analytics.Infrastructure.Data;

public class AnalyticsDbContext(DbContextOptions<AnalyticsDbContext> options) : EfContext(options)
{
    public DbSet<AnonymousVisitor> AnonymousVisitors => Set<AnonymousVisitor>();
    public DbSet<VisitorSession> VisitorSessions => Set<VisitorSession>();
    public DbSet<QuestionView> QuestionViews => Set<QuestionView>();
    public DbSet<QuestionAttempt> QuestionAttempts => Set<QuestionAttempt>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("Analytics");

        modelBuilder.Entity<AnonymousVisitor>(entity =>
        {
            entity.ToTable("AnonymousVisitors");
            entity.HasKey(visitor => visitor.Id);
            entity.Property(visitor => visitor.CreatedAt).HasColumnType("timestamp with time zone");
            entity.Property(visitor => visitor.LastSeenAt).HasColumnType("timestamp with time zone");
        });

        modelBuilder.Entity<VisitorSession>(entity =>
        {
            entity.ToTable("VisitorSessions");
            entity.HasKey(session => session.Id);
            entity.Property(session => session.StartedAt).HasColumnType("timestamp with time zone");
            entity.Property(session => session.LastActivityAt).HasColumnType("timestamp with time zone");
            entity.Property(session => session.EndedAt).HasColumnType("timestamp with time zone");
            entity.HasIndex(session => session.StartedAt);
            entity.HasIndex(session => new { session.VisitorId, session.EndedAt })
                .HasFilter("\"EndedAt\" IS NULL");
            entity.HasOne(session => session.Visitor)
                .WithMany(visitor => visitor.Sessions)
                .HasForeignKey(session => session.VisitorId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<QuestionView>(entity =>
        {
            entity.ToTable("QuestionViews");
            entity.HasKey(view => view.Id);
            entity.Property(view => view.QuestionId).HasMaxLength(200).IsRequired();
            entity.Property(view => view.Context)
                .HasConversion(
                    context => context.ToString(),
                    value => Enum.Parse<QuestionViewContext>(value, ignoreCase: true))
                .HasMaxLength(20)
                .IsRequired();
            entity.Property(view => view.CreatedAt).HasColumnType("timestamp with time zone");
            // Sem sessão (anônimo) o SessionId é null; no Postgres nulls são distintos, então
            // a unicidade só deduplica visualizações de quem consentiu.
            entity.HasIndex(view => new { view.SessionId, view.QuestionId, view.Context }).IsUnique();
            entity.HasIndex(view => view.CreatedAt);
            entity.HasOne(view => view.Session)
                .WithMany(session => session.QuestionViews)
                .HasForeignKey(view => view.SessionId)
                .IsRequired(false)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<QuestionAttempt>(entity =>
        {
            entity.ToTable("QuestionAttempts");
            entity.HasKey(attempt => attempt.Id);
            entity.Property(attempt => attempt.QuestionId).HasMaxLength(200).IsRequired();
            entity.Property(attempt => attempt.OptionSelected).HasMaxLength(200).IsRequired();
            entity.Property(attempt => attempt.CreatedAt).HasColumnType("timestamp with time zone");
            entity.HasIndex(attempt => new { attempt.SessionId, attempt.QuestionId }).IsUnique();
            entity.HasIndex(attempt => attempt.CreatedAt);
            entity.HasOne(attempt => attempt.Session)
                .WithMany(session => session.QuestionAttempts)
                .HasForeignKey(attempt => attempt.SessionId)
                .IsRequired(false)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}

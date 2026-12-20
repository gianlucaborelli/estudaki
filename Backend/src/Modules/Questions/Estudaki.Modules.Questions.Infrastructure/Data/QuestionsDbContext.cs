using Estudaki.Commons.Core.AI.Consultations;
using Estudaki.Commons.Core.Data.Context;
using Estudaki.Modules.Questions.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Estudaki.Modules.Questions.Infrastructure.Data;

public class QuestionsDbContext : EfContext
{
    /// <summary>Shadow property mapped to Postgres <c>xmin</c> (optimistic concurrency of the reviews).</summary>
    internal const string RowVersion = "Version";

    public QuestionsDbContext(DbContextOptions<QuestionsDbContext> options)
        : base(options)
    {
    }

    public DbSet<Area> Areas => Set<Area>();
    public DbSet<QuestionReviewRequest> QuestionReviews => Set<QuestionReviewRequest>();
    public DbSet<QuestionReviewDecision> QuestionReviewDecisions => Set<QuestionReviewDecision>();
    public DbSet<QuestionReviewNote> QuestionReviewNotes => Set<QuestionReviewNote>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.HasDefaultSchema("Questions");

        builder.Entity<Area>(entity =>
        {
            entity.ToTable("Areas", "Questions");

            entity.HasKey(a => a.Id);

            entity.Property(a => a.Id)
                .HasMaxLength(10)
                .IsRequired();

            entity.Property(a => a.Name)
                .HasMaxLength(Area.NameMaxLength)
                .IsRequired();

            entity.Property(a => a.Type)
                .HasMaxLength(20)
                .IsRequired();

            entity.Property(a => a.CreatedAt)
                .IsRequired();

            entity.HasIndex(a => new { a.Type, a.Name });
        });

        builder.Entity<QuestionReviewRequest>(entity =>
        {
            entity.ToTable("QuestionAiConsultations", "Questions");
            entity.HasKey(review => review.Id);
            entity.Property(review => review.Id).ValueGeneratedNever();
            entity.Property(review => review.QuestionId).HasMaxLength(24).IsRequired();
            entity.Property(review => review.PublicNoticeId).HasMaxLength(24).IsRequired();
            entity.Property(review => review.Type)
                .HasConversion(type => type.ToString(), value => Enum.Parse<AiConsultationType>(value))
                .HasMaxLength(40)
                .IsRequired();
            entity.Property(review => review.Status)
                .HasConversion(status => status.ToString(), value => Enum.Parse<QuestionReviewStatus>(value))
                .HasMaxLength(20)
                .IsRequired();
            entity.Property(review => review.Error).HasMaxLength(40);
            entity.Property(review => review.RequestedBy).HasMaxLength(120).IsRequired();
            entity.Property(review => review.RequestedAt).HasColumnType("timestamp with time zone");
            entity.Property(review => review.CompletedAt).HasColumnType("timestamp with time zone");
            entity.Property(review => review.DecidedAt).HasColumnType("timestamp with time zone");
            entity.Property<uint>(RowVersion).IsRowVersion();
            entity.Ignore(review => review.IsInProgress);

            entity.HasMany(review => review.Decisions)
                .WithOne()
                .HasForeignKey(decision => decision.ConsultationId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.Navigation(review => review.Decisions).HasField("_decisions");

            entity.HasIndex(review => new { review.PublicNoticeId, review.Status })
                .HasDatabaseName("IX_QuestionAiConsultations_PublicNoticeId_Status");
            entity.HasIndex(review => new { review.QuestionId, review.RequestedAt })
                .HasDatabaseName("IX_QuestionAiConsultations_QuestionId_RequestedAt");
            // At most one open review per question and type (FR-004), even with concurrent requests.
            entity.HasIndex(review => new { review.QuestionId, review.Type })
                .IsUnique()
                .HasFilter("\"Status\" IN ('Pending','AwaitingDecision')")
                .HasDatabaseName("UX_QuestionAiConsultations_Open");
        });

        builder.Entity<QuestionReviewDecision>(entity =>
        {
            entity.ToTable("QuestionAiConsultationDecisions", "Questions");
            entity.HasKey(decision => new { decision.ConsultationId, decision.Field });
            entity.Property(decision => decision.Field).HasMaxLength(60).IsRequired();
            entity.Property(decision => decision.Decision)
                .HasConversion(value => value.ToString(), value => Enum.Parse<ReviewDecision>(value))
                .HasMaxLength(20)
                .IsRequired();
            entity.Property(decision => decision.DecidedBy).HasMaxLength(120).IsRequired();
            entity.Property(decision => decision.DecidedAt).HasColumnType("timestamp with time zone");

            entity.OwnsMany(decision => decision.Changes, change =>
            {
                change.ToTable("QuestionAiConsultationChangeDecisions", "Questions");
                change.WithOwner().HasForeignKey(nameof(QuestionReviewDecision.ConsultationId), nameof(QuestionReviewDecision.Field));
                change.HasKey(nameof(QuestionReviewDecision.ConsultationId), nameof(QuestionReviewDecision.Field),
                    nameof(QuestionReviewChangeDecision.ChangeId));
                change.Property(item => item.ChangeId).HasMaxLength(40).IsRequired();
                change.Property(item => item.Decision)
                    .HasConversion(value => value.ToString(), value => Enum.Parse<ReviewDecision>(value))
                    .HasMaxLength(10)
                    .IsRequired();
                change.Property(item => item.Removed).IsRequired();
                change.Property(item => item.Inserted).IsRequired();
            });
            entity.Navigation(decision => decision.Changes).HasField("_changes");
        });

        builder.Entity<QuestionReviewNote>(entity =>
        {
            entity.ToTable("QuestionReviewNotes", "Questions");
            entity.HasKey(note => note.Id);
            entity.Property(note => note.Id).ValueGeneratedNever();
            entity.Property(note => note.TargetType)
                .HasConversion(value => value.ToString(), value => Enum.Parse<ReviewNoteTarget>(value))
                .HasMaxLength(20)
                .IsRequired();
            entity.Property(note => note.TargetId).HasMaxLength(24).IsRequired();
            entity.Property(note => note.Field).HasMaxLength(60).IsRequired();
            entity.Property(note => note.Removed).IsRequired();
            entity.Property(note => note.Inserted).IsRequired();
            entity.Property(note => note.ContextBefore).HasMaxLength(QuestionReviewNote.ContextMaxLength).IsRequired();
            entity.Property(note => note.ContextAfter).HasMaxLength(QuestionReviewNote.ContextMaxLength).IsRequired();
            entity.Property(note => note.Note).HasMaxLength(QuestionReviewNote.NoteMaxLength).IsRequired();
            entity.Property(note => note.CreatedBy).HasMaxLength(120).IsRequired();
            entity.Property(note => note.CreatedAt).HasColumnType("timestamp with time zone");
            entity.HasIndex(note => new { note.TargetType, note.TargetId })
                .HasDatabaseName("IX_QuestionReviewNotes_TargetType_TargetId");
        });
    }
}

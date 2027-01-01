using Estudaki.Commons.Core.AI.Consultations;
using Estudaki.Commons.Core.Data.Context;
using Estudaki.Modules.Ai.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Estudaki.Modules.Ai.Infrastructure.Data;

/// <summary>Relational data of the AI module (schema <c>Ai</c>).</summary>
public class AiDbContext(DbContextOptions<AiDbContext> options) : EfContext(options)
{
    public const string Schema = "Ai";

    public DbSet<AiConsultation> Consultations => Set<AiConsultation>();

    public DbSet<AiConsultationComplement> ConsultationComplements => Set<AiConsultationComplement>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);

        modelBuilder.Entity<AiConsultation>(entity =>
        {
            entity.ToTable("Consultations");
            entity.HasKey(consultation => consultation.Id);
            entity.Property(consultation => consultation.Id).ValueGeneratedNever();
            entity.Property(consultation => consultation.Type)
                .HasConversion(
                    type => type.ToString(),
                    value => Enum.Parse<AiConsultationType>(value))
                .HasMaxLength(40)
                .IsRequired();
            entity.Property(consultation => consultation.Reference).HasMaxLength(120);
            entity.Property(consultation => consultation.PromptName).HasMaxLength(80).IsRequired();
            entity.Property(consultation => consultation.PromptHash).HasColumnType("char(64)");
            entity.Property(consultation => consultation.Model).HasMaxLength(80);
            entity.Property(consultation => consultation.Status)
                .HasConversion(
                    status => status.ToString(),
                    value => Enum.Parse<AiConsultationStatus>(value))
                .HasMaxLength(20)
                .IsRequired();
            entity.Property(consultation => consultation.Error).HasMaxLength(40);
            entity.Property(consultation => consultation.ErrorDetail).HasMaxLength(AiConsultation.ErrorDetailMaxLength);
            entity.Property(consultation => consultation.RequestedBy).HasMaxLength(120).IsRequired();
            entity.Property(consultation => consultation.RequestedAt).HasColumnType("timestamp with time zone");
            entity.Property(consultation => consultation.StartedAt).HasColumnType("timestamp with time zone");
            entity.Property(consultation => consultation.CompletedAt).HasColumnType("timestamp with time zone");
            entity.Ignore(consultation => consultation.IsFinal);
            entity.HasMany(consultation => consultation.Complements)
                .WithOne()
                .HasForeignKey(complement => complement.ConsultationId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.Navigation(consultation => consultation.Complements).UsePropertyAccessMode(PropertyAccessMode.Field);

            entity.HasIndex(consultation => consultation.Reference)
                .HasDatabaseName("IX_Consultations_Reference");
            entity.HasIndex(consultation => new { consultation.RequestedAt, consultation.Model })
                .HasDatabaseName("IX_Consultations_RequestedAt_Model");
        });

        modelBuilder.Entity<AiConsultationComplement>(entity =>
        {
            entity.ToTable("ConsultationComplements");
            entity.HasKey(complement => new { complement.ConsultationId, complement.Position });
            entity.Property(complement => complement.Position).ValueGeneratedNever();
            entity.Property(complement => complement.PromptName).HasMaxLength(80).IsRequired();
            entity.Property(complement => complement.Title).HasMaxLength(AIPromptComplement.MaxTitleLength).IsRequired();
            entity.Property(complement => complement.PromptHash).HasColumnType("char(64)").IsRequired();

            entity.HasIndex(complement => new { complement.PromptName, complement.PromptHash })
                .HasDatabaseName("IX_ConsultationComplements_PromptName_PromptHash");
        });
    }
}

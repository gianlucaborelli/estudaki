namespace Estudaki.Modules.Questions.Domain.Entities;

/// <summary>What a review note belongs to.</summary>
public enum ReviewNoteTarget
{
    Question,
    /// <summary>A shared support text: the note holds for every question that uses it.</summary>
    QuestionSupport
}

/// <summary>
/// Why a suggested change was rejected (e.g. "the original booklet has this error"), FR-034. It is
/// sent to the AI in later reviews and hides an exact repetition of the same change (FR-035, FR-036).
/// It cannot be edited or deleted.
/// </summary>
public sealed class QuestionReviewNote
{
    public const int NoteMaxLength = 500;
    public const int ContextMaxLength = 400;

    public Guid Id { get; private set; }
    public ReviewNoteTarget TargetType { get; private set; }
    public string TargetId { get; private set; } = string.Empty;
    public string Field { get; private set; } = string.Empty;
    public string Removed { get; private set; } = string.Empty;
    public string Inserted { get; private set; } = string.Empty;
    public string ContextBefore { get; private set; } = string.Empty;
    public string ContextAfter { get; private set; } = string.Empty;
    public string Note { get; private set; } = string.Empty;
    public Guid ConsultationId { get; private set; }
    public string CreatedBy { get; private set; } = string.Empty;
    public DateTime CreatedAt { get; private set; }

    private QuestionReviewNote()
    {
    }

    public static QuestionReviewNote Create(
        ReviewNoteTarget targetType,
        string targetId,
        string field,
        string removed,
        string inserted,
        string contextBefore,
        string contextAfter,
        string note,
        Guid consultationId,
        string createdBy,
        DateTime now)
    {
        if (string.IsNullOrWhiteSpace(targetId))
            throw new ArgumentException("The target id is required.", nameof(targetId));
        if (string.IsNullOrWhiteSpace(note) || note.Trim().Length > NoteMaxLength)
            throw new ArgumentException($"The note must have 1 to {NoteMaxLength} characters.", nameof(note));

        return new QuestionReviewNote
        {
            Id = Guid.CreateVersion7(),
            TargetType = targetType,
            TargetId = targetId,
            Field = field,
            Removed = removed,
            Inserted = inserted,
            ContextBefore = Truncate(contextBefore),
            ContextAfter = Truncate(contextAfter),
            Note = note.Trim(),
            ConsultationId = consultationId,
            CreatedBy = createdBy,
            CreatedAt = now
        };
    }

    private static string Truncate(string context)
        => context.Length <= ContextMaxLength ? context : context[..ContextMaxLength];
}

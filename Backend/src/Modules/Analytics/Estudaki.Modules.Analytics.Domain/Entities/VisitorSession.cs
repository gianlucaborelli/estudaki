namespace Estudaki.Modules.Analytics.Domain.Entities;

public class VisitorSession
{
    public Guid Id { get; set; }
    public Guid VisitorId { get; set; }
    public DateTime StartedAt { get; set; }
    public DateTime LastActivityAt { get; set; }
    public DateTime? EndedAt { get; set; }
    public AnonymousVisitor Visitor { get; set; } = null!;
    public ICollection<QuestionView> QuestionViews { get; set; } = [];
    public ICollection<QuestionAttempt> QuestionAttempts { get; set; } = [];
}

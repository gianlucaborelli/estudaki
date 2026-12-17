namespace Estudaki.Modules.Analytics.Domain.Entities;

public class AnonymousVisitor
{
    public Guid Id { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime LastSeenAt { get; set; }
    public ICollection<VisitorSession> Sessions { get; set; } = [];
}

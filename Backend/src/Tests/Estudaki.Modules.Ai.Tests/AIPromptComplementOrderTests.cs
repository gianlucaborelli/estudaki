using Estudaki.Commons.Core.AI.Consultations;
using Estudaki.Modules.Ai.Domain.Entities;

namespace Estudaki.Modules.Ai.Tests;

public class AIPromptComplementOrderTests
{
    private static readonly DateTime Now = new(2027, 1, 1, 10, 0, 0, DateTimeKind.Utc);

    private static AIPrompt Complement(string title, int minutes) => AIPrompt.CreateComplement(
        "review-question", AiConsultationType.QuestionReview, "BarExam", title, title, true, "ana", Now.AddMinutes(minutes));

    private static AIPromptComplementOrder Empty() => AIPromptComplementOrder.Empty(AiConsultationType.QuestionReview, "BarExam");

    private static IEnumerable<string> Titles(IEnumerable<AIPrompt> prompts) => prompts.Select(prompt => prompt.Complement!.Title);

    [Fact]
    public void Without_a_stored_order_the_creation_order_counts()
    {
        var order = Empty();

        Assert.Equal("QuestionReview:BarExam", order.Id);
        Assert.Equal(0, order.Revision);
        Assert.Equal(["a", "b", "c"], Titles(order.Sort([Complement("c", 3), Complement("a", 1), Complement("b", 2)])));
    }

    [Fact]
    public void Ordered_names_come_first_then_the_others_and_unknown_names_are_ignored()
    {
        var (a, b, c, d) = (Complement("a", 1), Complement("b", 2), Complement("c", 3), Complement("d", 4));
        var order = Empty();
        order.Reorder([c.Name, "deleted", a.Name]);

        Assert.Equal(["c", "a", "b", "d"], Titles(order.Sort([d, b, a, c])));
    }

    [Fact]
    public void Same_creation_time_is_resolved_by_name()
    {
        var complements = new[] { Complement("a", 1), Complement("b", 1), Complement("c", 1) };

        Assert.Equal(complements.Select(item => item.Name).Order(StringComparer.Ordinal),
            Empty().Sort(complements).Select(item => item.Name));
    }

    [Fact]
    public void Reordering_counts_a_revision_and_refuses_repeated_names()
    {
        var order = Empty();

        order.Reorder(["b", "a"]);
        Assert.Equal(1, order.Revision);
        Assert.Equal(["b", "a"], order.Names);
        Assert.Throws<ArgumentException>(() => order.Reorder(["a", "a"]));
        Assert.Equal(1, order.Revision);
    }
}

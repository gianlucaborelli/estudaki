namespace Estudaki.Modules.Ai.Tests;

public class GetAIPromptComplementsQueryHandlerTests
{
    private readonly ComplementTestContext _context = new();

    [Fact]
    public async Task Lists_every_category_with_its_complements_in_the_order_sent()
    {
        var first = _context.Add("First");
        var second = _context.Add("Second", active: false);
        _context.Add("School", category: "SchoolExam");
        await _context.Reorder([second.Name, first.Name]);

        var categories = (await _context.List())!;

        Assert.Equal(["UniversityEntranceExam", "PublicServiceExam", "BarExam", "NationalExam", "SchoolExam"],
            categories.Select(category => category.Category));
        Assert.Equal([0L, 0, 1, 0, 0], categories.Select(category => category.OrderRevision));
        Assert.Empty(categories[0].Complements);
        Assert.Equal([("Second", false), ("First", true)],
            categories[2].Complements.Select(item => (item.Title, item.IsActive)));
        var item = categories[2].Complements[1];
        Assert.Equal((first.Name, first.EffectiveCurrentHash, first.InUseSince, "ana@example.com", 1L),
            (item.Name, item.CurrentHash, item.InUseSince, item.InUseBy, item.Revision));
    }

    [Fact]
    public async Task Only_default_prompts_have_complements()
    {
        Assert.Null(await _context.List("nothing"));
        Assert.Null(await _context.List(_context.Add("OAB").Name));
    }
}

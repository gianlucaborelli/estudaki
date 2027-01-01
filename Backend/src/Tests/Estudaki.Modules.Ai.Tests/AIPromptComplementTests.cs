using Estudaki.Commons.Core.AI.Consultations;
using Estudaki.Modules.Ai.Domain.Entities;

namespace Estudaki.Modules.Ai.Tests;

public class AIPromptComplementTests
{
    private const string By = "ana@example.com";
    private static readonly DateTime T1 = new(2027, 1, 1, 10, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime T2 = T1.AddHours(1);
    private static readonly DateTime T3 = T1.AddHours(2);

    private static AIPrompt New(string title = "Áreas da OAB", string category = "BarExam", string text = "one", bool active = true)
        => AIPrompt.CreateComplement("review-question", AiConsultationType.QuestionReview, category, title, text, active, By, T1);

    // ---- Creation ----

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Starts_with_one_version_and_the_chosen_state(bool active)
    {
        var complement = New(title: "  Áreas da OAB ", text: "a\r\nb", active: active);

        Assert.Matches("^review-question-[0-9a-f]{32}$", complement.Name);
        Assert.Equal("Áreas da OAB", complement.Complement!.Title);
        Assert.Equal("BarExam", complement.Complement.Category);
        Assert.Equal(AiConsultationType.QuestionReview, complement.Complement.ConsultationType);
        Assert.Null(complement.Description);
        Assert.Equal("a\nb", complement.Content);
        Assert.Equal(active, complement.IsActive);
        Assert.Equal(1, complement.Revision);
        Assert.Single(complement.Versions);
        Assert.Equal(AIPromptChangeReason.NewVersion, Assert.Single(complement.Changes).Reason);
        Assert.Equal(By, complement.InUseBy);
    }

    [Fact]
    public void Names_are_never_repeated() => Assert.NotEqual(New().Name, New().Name);

    [Theory]
    [InlineData("", "BarExam")]
    [InlineData("   ", "BarExam")]
    [InlineData("ok", "Unknown")]
    [InlineData("ok", "barexam")]
    public void Blank_title_and_unknown_category_are_refused(string title, string category)
        => Assert.Throws<ArgumentException>(() => New(title, category));

    [Fact]
    public void Title_is_limited_after_trimming()
    {
        Assert.Equal(100, New($" {new string('a', 100)} ").Complement!.Title.Length);
        Assert.Throws<ArgumentException>(() => New(new string('a', 101)));
    }

    // ---- Save ----

    [Fact]
    public void Saving_reports_what_changed()
    {
        var complement = New();

        Assert.Equal(AIPromptSaveOutcome.Unchanged, complement.SaveComplement(" Áreas da OAB ", "one", By, T2));
        Assert.Equal(1, complement.Revision);
        Assert.Equal(AIPromptSaveOutcome.TitleUpdated, complement.SaveComplement("Outro", "one", By, T2));
        Assert.Equal("Outro", complement.Complement!.Title);
        Assert.Equal(T1, complement.InUseSince);
        Assert.Equal(AIPromptSaveOutcome.Created, complement.SaveComplement("Outro", "two", By, T2));
        Assert.Equal(AIPromptSaveOutcome.Reused, complement.SaveComplement("Mais um", "one", By, T3));
        Assert.Equal("Mais um", complement.Complement.Title);
        Assert.Equal(2, complement.Versions.Count);
        Assert.Equal(4, complement.Revision);
    }

    [Fact]
    public void Writing_an_inactive_complement_keeps_it_inactive()
    {
        var complement = New(active: false);
        var first = complement.EffectiveCurrentHash;

        complement.SaveComplement("Título", "two", By, T2);
        Assert.False(complement.IsActive);

        Assert.Equal(AIPromptRevertOutcome.Reverted, complement.Revert(first, By, T3));
        Assert.False(complement.IsActive);
        Assert.Equal("one", complement.Content);
    }

    // ---- Active ----

    [Fact]
    public void Activating_changes_neither_versions_nor_changes()
    {
        var complement = New();

        Assert.False(complement.SetActive(true, T2));
        Assert.Equal(1, complement.Revision);
        Assert.True(complement.SetActive(false, T2));
        Assert.False(complement.IsActive);
        Assert.Equal(2, complement.Revision);
        Assert.Single(complement.Versions);
        Assert.Single(complement.Changes);
        Assert.Equal(T1, complement.InUseSince);
    }

    // ---- Defaults and complements do not mix ----

    [Fact]
    public void Each_kind_has_its_own_writes()
    {
        var standard = AIPrompt.Create("review-question", "text", null, By, T1);

        Assert.Throws<InvalidOperationException>(() => New().Save("text", null, By, T2));
        Assert.Throws<InvalidOperationException>(() => standard.SaveComplement("title", "text", By, T2));
        Assert.Throws<InvalidOperationException>(() => standard.SetActive(false, T2));
    }

    [Fact]
    public void Writing_a_default_prompt_still_reactivates_it()
    {
        var standard = AIPrompt.Create("review-question", "one", null, By, T1);
        var first = standard.EffectiveCurrentHash;
        standard.Deactivate();
        standard.Save("two", null, By, T2);
        Assert.True(standard.IsActive);

        standard.Deactivate();
        standard.Revert(first, By, T3);
        Assert.True(standard.IsActive);
    }
}

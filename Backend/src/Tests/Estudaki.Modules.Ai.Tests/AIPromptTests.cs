using Estudaki.Modules.Ai.Domain.Entities;

namespace Estudaki.Modules.Ai.Tests;

public class AIPromptTests
{
    private const string By = "ana@example.com";
    private static readonly DateTime T1 = new(2026, 12, 30, 10, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime T2 = T1.AddHours(1);
    private static readonly DateTime T3 = T1.AddHours(2);

    /// <summary>The public constructor yields what is in the database today: text without history.</summary>
    private static AIPrompt Legacy(string content = "first") => new("review-question", content, "description");

    // ---- History start ----

    [Fact]
    public void Legacy_prompt_shows_its_text_as_the_first_version()
    {
        var prompt = Legacy("line\r\nother");

        Assert.Empty(prompt.Versions);
        Assert.Equal(0, prompt.Revision);
        Assert.True(prompt.IsActive);
        var version = Assert.Single(prompt.History);
        Assert.Equal("line\r\nother", version.Text);
        Assert.Equal(PromptHash.Compute("line\r\nother"), version.Hash);
        Assert.Equal(version.Hash, prompt.EffectiveCurrentHash);
        Assert.Equal(prompt.CreatedAt, version.CreatedAt);
        Assert.Null(version.CreatedBy);
        var change = Assert.Single(prompt.ChangeHistory);
        Assert.Equal(AIPromptChangeReason.HistoryStart, change.Reason);
        Assert.Null(change.FromHash);
        Assert.Equal(version.Hash, change.ToHash);
        Assert.Equal(prompt.CreatedAt, prompt.InUseSince);
        Assert.Null(prompt.InUseBy);
    }

    // ---- Create and save ----

    [Fact]
    public void Create_starts_with_one_version_in_use()
    {
        var prompt = AIPrompt.Create("review-question", "a\r\nb", "  ", By, T1);

        Assert.Equal("a\nb", prompt.Content);
        Assert.Null(prompt.Description);
        Assert.True(prompt.IsActive);
        Assert.Equal(1, prompt.Revision);
        Assert.Equal(T1, prompt.CreatedAt);
        Assert.Equal(By, Assert.Single(prompt.Versions).CreatedBy);
        var change = Assert.Single(prompt.Changes);
        Assert.Equal(AIPromptChangeReason.NewVersion, change.Reason);
        Assert.Null(change.FromHash);
        Assert.Equal(prompt.CurrentHash, change.ToHash);
    }

    [Fact]
    public void Saving_a_new_text_keeps_the_first_version_and_uses_the_new_one()
    {
        var prompt = Legacy();
        var first = prompt.EffectiveCurrentHash;
        var created = prompt.CreatedAt;

        var outcome = prompt.Save("second\r\nline", "description", By, T1);

        Assert.Equal(AIPromptSaveOutcome.Created, outcome);
        Assert.Equal("second\nline", prompt.Content);
        Assert.Equal(PromptHash.Compute("second\nline"), prompt.CurrentHash);
        Assert.Equal(1, prompt.Revision);
        Assert.Equal(T1, prompt.UpdatedAt);
        Assert.Equal([first, prompt.CurrentHash!], prompt.Versions.Select(version => version.Hash));
        Assert.Equal("first", prompt.Versions[0].Text);
        Assert.Equal(created, prompt.Versions[0].CreatedAt);
        Assert.Equal([AIPromptChangeReason.HistoryStart, AIPromptChangeReason.NewVersion], prompt.Changes.Select(change => change.Reason));
        Assert.Equal(created, prompt.Changes[0].ChangedAt);
        Assert.Equal(first, prompt.Changes[1].FromHash);
        Assert.Equal(By, prompt.Changes[1].ChangedBy);
        Assert.Equal(T1, prompt.InUseSince);
        Assert.Equal(By, prompt.InUseBy);
    }

    [Fact]
    public void Saving_the_same_text_and_description_changes_nothing()
    {
        var prompt = Legacy();

        Assert.Equal(AIPromptSaveOutcome.Unchanged, prompt.Save("first", "description", By, T1));
        Assert.Equal(0, prompt.Revision);
        Assert.Null(prompt.UpdatedAt);
        Assert.Empty(prompt.Versions);
    }

    [Fact]
    public void Saving_only_the_description_creates_no_version_and_keeps_when_it_came_into_use()
    {
        var prompt = AIPrompt.Create("review-question", "text", null, By, T1);

        Assert.Equal(AIPromptSaveOutcome.DescriptionUpdated, prompt.Save("text", "new", "bia@example.com", T2));
        Assert.Equal("new", prompt.Description);
        Assert.Equal(2, prompt.Revision);
        Assert.Equal(T2, prompt.UpdatedAt);
        Assert.Single(prompt.Versions);
        Assert.Single(prompt.Changes);
        Assert.Equal(T1, prompt.InUseSince);
        Assert.Equal(By, prompt.InUseBy);
    }

    [Theory]
    [InlineData("first")]
    [InlineData("first\r\nline")]
    public void Saving_the_same_text_of_an_inactive_prompt_only_reactivates_it(string text)
    {
        var prompt = Legacy(text);
        prompt.Deactivate();

        Assert.Equal(AIPromptSaveOutcome.Reactivated, prompt.Save(text, "description", By, T1));
        Assert.True(prompt.IsActive);
        Assert.Equal(text, prompt.Content);
        Assert.Equal(1, prompt.Revision);
        Assert.Single(prompt.Versions);
        Assert.Equal(AIPromptChangeReason.HistoryStart, Assert.Single(prompt.Changes).Reason);
    }

    [Fact]
    public void Saving_a_new_text_reactivates_an_inactive_prompt()
    {
        var prompt = Legacy();
        prompt.Deactivate();

        Assert.Equal(AIPromptSaveOutcome.Created, prompt.Save("second", null, By, T1));
        Assert.True(prompt.IsActive);
    }

    [Fact]
    public void Saving_the_text_of_an_old_version_reuses_it()
    {
        var prompt = AIPrompt.Create("review-question", "one", null, By, T1);
        var one = prompt.CurrentHash;
        prompt.Save("two", null, By, T2);

        Assert.Equal(AIPromptSaveOutcome.Reused, prompt.Save("one", null, "bia@example.com", T3));
        Assert.Equal(one, prompt.CurrentHash);
        Assert.Equal("one", prompt.Content);
        Assert.Equal(2, prompt.Versions.Count);
        Assert.Equal(AIPromptChangeReason.ReusedText, prompt.Changes[^1].Reason);
        Assert.Equal("bia@example.com", prompt.InUseBy);
        Assert.Equal(T3, prompt.InUseSince);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" \n ")]
    public void Blank_text_is_refused(string text)
    {
        Assert.Throws<ArgumentException>(() => AIPrompt.Create("review-question", text, null, By, T1));
        Assert.Throws<ArgumentException>(() => Legacy().Save(text, null, By, T1));
    }

    [Fact]
    public void Text_and_description_over_the_limit_are_refused()
    {
        Assert.Throws<ArgumentException>(() => Legacy().Save(new string('a', AIPrompt.MaxContentLength + 1), null, By, T1));
        Assert.Throws<ArgumentException>(() => Legacy().Save("ok", new string('a', AIPrompt.MaxDescriptionLength + 1), By, T1));
    }

    // ---- Revert ----

    [Fact]
    public void Reverting_uses_the_old_version_and_removes_nothing()
    {
        var prompt = Legacy();
        var first = prompt.EffectiveCurrentHash;
        prompt.Save("second", "description", By, T1);
        var second = prompt.CurrentHash;

        Assert.Equal(AIPromptRevertOutcome.Reverted, prompt.Revert(first, "bia@example.com", T2));
        Assert.Equal(first, prompt.CurrentHash);
        Assert.Equal("first", prompt.Content);
        Assert.Equal(2, prompt.Revision);
        Assert.Equal(T2, prompt.UpdatedAt);
        Assert.Equal(2, prompt.Versions.Count);
        var change = prompt.Changes[^1];
        Assert.Equal(AIPromptChangeReason.Revert, change.Reason);
        Assert.Equal(second, change.FromHash);
        Assert.Equal(first, change.ToHash);
        Assert.Equal(T2, prompt.InUseSince);
        Assert.Equal("bia@example.com", prompt.InUseBy);
    }

    [Fact]
    public void Reverting_to_the_version_in_use_or_to_an_unknown_one_changes_nothing()
    {
        var prompt = Legacy();

        Assert.Equal(AIPromptRevertOutcome.AlreadyCurrent, prompt.Revert(prompt.EffectiveCurrentHash, By, T1));
        Assert.Equal(AIPromptRevertOutcome.VersionNotFound, prompt.Revert(PromptHash.Compute("other"), By, T1));
        Assert.Equal(0, prompt.Revision);
        Assert.Empty(prompt.Versions);
    }
}

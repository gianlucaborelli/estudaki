using Estudaki.Commons.Core.AI.Consultations;
using Estudaki.Commons.Core.Data;
using Estudaki.Commons.Core.Models;

namespace Estudaki.Modules.Ai.Domain.Entities;

public enum AIPromptSaveOutcome
{
    /// <summary>A new version was created and is in use.</summary>
    Created,

    /// <summary>The text was equal to an old version, which is in use again.</summary>
    Reused,
    DescriptionUpdated,

    /// <summary>Only the title of a complement changed (#49).</summary>
    TitleUpdated,
    Unchanged,

    /// <summary>An inactive prompt is in use again with the same version.</summary>
    Reactivated
}

public enum AIPromptRevertOutcome
{
    Reverted,
    AlreadyCurrent,
    VersionNotFound
}

/// <summary>
/// Prompt with immutable versions, identified by the hash of the text (#42). <see cref="Content"/> is
/// always the text in use, the one the consultations read. Documents registered before the versions
/// have no history: their text is shown as the first version and stored as such on the first write.
/// <para>
/// With a <see cref="Complement"/> it is a complementary prompt of a category (#49): same versions, but
/// only <see cref="SetActive"/> changes whether it is active.
/// </para>
/// </summary>
[CollectionName("ai_prompts")]
public sealed class AIPrompt : Entity
{
    public const int MaxContentLength = 50_000;
    public const int MaxDescriptionLength = 500;

    public string Name { get; private set; } = string.Empty;
    public string Content { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public bool IsActive { get; private set; } = true;
    public DateTime CreatedAt { get; private set; }

    /// <summary>Last write of any kind; see <see cref="InUseSince"/> for the version in use.</summary>
    public DateTime? UpdatedAt { get; private set; }

    /// <summary>Null while the history was not stored; see <see cref="EffectiveCurrentHash"/>.</summary>
    public string? CurrentHash { get; private set; }

    /// <summary>Incremented on every write, to refuse concurrent edits.</summary>
    public long Revision { get; private set; }

    public IReadOnlyList<AIPromptVersion> Versions { get; private set; } = [];
    public IReadOnlyList<AIPromptChange> Changes { get; private set; } = [];

    /// <summary>Null in a default prompt.</summary>
    public AIPromptComplement? Complement { get; private set; }

    private AIPrompt() { }

    /// <summary>Prompt without stored history, as registered directly in the database.</summary>
    public AIPrompt(string name, string content, string? description = null)
    {
        Name = name;
        Content = content;
        Description = description;
        CreatedAt = DateTime.UtcNow;
    }

    /// <summary>Versions from the oldest to the newest, including the one of a prompt without stored history.</summary>
    public IReadOnlyList<AIPromptVersion> History => Versions.Count > 0 ? Versions : [StartVersion()];

    /// <summary>Changes from the oldest to the newest, including the start of the history.</summary>
    public IReadOnlyList<AIPromptChange> ChangeHistory => Changes.Count > 0 ? Changes : [StartChange()];

    public string EffectiveCurrentHash => CurrentHash ?? PromptHash.Compute(Content);

    /// <summary>When the version in use came into use (not changed by the description).</summary>
    public DateTime InUseSince => ChangeHistory[^1].ChangedAt;

    /// <summary>Who put the version in use; null when it is the start of the history.</summary>
    public string? InUseBy => ChangeHistory[^1].ChangedBy;

    /// <summary>Registers a prompt that the code uses and had no text yet.</summary>
    public static AIPrompt Create(string name, string text, string? description, string by, DateTime now)
    {
        Validate(text, description);

        var prompt = new AIPrompt { Name = name, Description = Blank(description), CreatedAt = now };
        prompt.AddVersion(NormalizeLineBreaks(text), null, by, now);
        prompt.Touch(now);
        return prompt;
    }

    /// <summary>Registers a complement of a default prompt. Its name is generated: the title can change.</summary>
    public static AIPrompt CreateComplement(string defaultName, AiConsultationType type, string category, string title,
        string text, bool active, string by, DateTime now)
    {
        Validate(text, null);

        var prompt = new AIPrompt
        {
            Name = $"{defaultName}-{Guid.NewGuid():N}",
            Complement = AIPromptComplement.Create(type, category, title),
            IsActive = active,
            CreatedAt = now
        };
        prompt.AddVersion(NormalizeLineBreaks(text), null, by, now);
        prompt.Touch(now);
        return prompt;
    }

    /// <summary>
    /// Saves the text and the description. A text that differs from the one in use becomes the version
    /// in use; every write also activates the prompt.
    /// </summary>
    public AIPromptSaveOutcome Save(string text, string? description, string by, DateTime now)
    {
        if (Complement is not null)
            throw new InvalidOperationException($"Prompt {Name} is a complement.");
        Validate(text, description);

        var outcome = ChangeText(text, by, now);
        if (outcome == AIPromptSaveOutcome.Unchanged)
        {
            if (!IsActive)
                outcome = AIPromptSaveOutcome.Reactivated;
            else if (Blank(description) != Blank(Description))
                outcome = AIPromptSaveOutcome.DescriptionUpdated;
            else
                return outcome;
        }

        StoreHistoryStart();
        Description = Blank(description);
        Touch(now);
        return outcome;
    }

    /// <summary>Saves the title and the text of a complement, without changing whether it is active.</summary>
    public AIPromptSaveOutcome SaveComplement(string title, string text, string by, DateTime now)
    {
        var complement = RequireComplement().WithTitle(title);
        Validate(text, null);

        var outcome = ChangeText(text, by, now);
        if (outcome == AIPromptSaveOutcome.Unchanged)
        {
            if (complement.Title == Complement!.Title)
                return outcome;
            outcome = AIPromptSaveOutcome.TitleUpdated;
        }

        Complement = complement;
        Touch(now);
        return outcome;
    }

    /// <summary>
    /// Turns a complement on or off, without a version nor a change of the version in use. Returns false
    /// when it already was like that.
    /// </summary>
    public bool SetActive(bool active, DateTime now)
    {
        RequireComplement();
        if (IsActive == active)
            return false;

        IsActive = active;
        Touch(now);
        return true;
    }

    /// <summary>Puts an old version back in use. Nothing is removed from the history.</summary>
    public AIPromptRevertOutcome Revert(string hash, string by, DateTime now)
    {
        if (hash == EffectiveCurrentHash)
            return AIPromptRevertOutcome.AlreadyCurrent;
        if (History.All(version => version.Hash != hash))
            return AIPromptRevertOutcome.VersionNotFound;

        StoreHistoryStart();
        Use(hash, AIPromptChangeReason.Revert, by, now);
        Touch(now);
        return AIPromptRevertOutcome.Reverted;
    }

    public void Deactivate() => IsActive = false;

    private AIPromptVersion StartVersion() => AIPromptVersion.Create(Content, UpdatedAt ?? CreatedAt, null);

    private AIPromptChange StartChange() => AIPromptChange.Create(
        null, EffectiveCurrentHash, AIPromptChangeReason.HistoryStart, UpdatedAt ?? CreatedAt, null);

    private AIPromptComplement RequireComplement()
        => Complement ?? throw new InvalidOperationException($"Prompt {Name} is not a complement.");

    /// <summary>Puts the text in use: <c>Created</c>, <c>Reused</c> or <c>Unchanged</c>.</summary>
    private AIPromptSaveOutcome ChangeText(string text, string by, DateTime now)
    {
        // The text in use is recognized before normalizing: a legacy text keeps its line breaks (and its hash).
        var current = EffectiveCurrentHash;
        if (PromptHash.Compute(text) != current)
            text = NormalizeLineBreaks(text);
        var hash = PromptHash.Compute(text);
        if (hash == current)
            return AIPromptSaveOutcome.Unchanged;

        StoreHistoryStart();
        if (Versions.Any(version => version.Hash == hash))
        {
            Use(hash, AIPromptChangeReason.ReusedText, by, now);
            return AIPromptSaveOutcome.Reused;
        }

        AddVersion(text, current, by, now);
        return AIPromptSaveOutcome.Created;
    }

    private void StoreHistoryStart()
    {
        if (Versions.Count > 0)
            return;

        Changes = [StartChange()];
        Versions = [StartVersion()];
        CurrentHash = Versions[0].Hash;
    }

    private void AddVersion(string text, string? fromHash, string by, DateTime now)
    {
        var version = AIPromptVersion.Create(text, now, by);
        Versions = [.. Versions, version];
        Changes = [.. Changes, AIPromptChange.Create(fromHash, version.Hash, AIPromptChangeReason.NewVersion, now, by)];
        CurrentHash = version.Hash;
        Content = version.Text;
    }

    private void Use(string hash, AIPromptChangeReason reason, string by, DateTime now)
    {
        Changes = [.. Changes, AIPromptChange.Create(CurrentHash, hash, reason, now, by)];
        CurrentHash = hash;
        Content = Versions.First(version => version.Hash == hash).Text;
    }

    private void Touch(DateTime now)
    {
        if (Complement is null)
            IsActive = true;
        UpdatedAt = now;
        Revision++;
    }

    private static void Validate(string text, string? description)
    {
        if (string.IsNullOrWhiteSpace(text))
            throw new ArgumentException("Prompt content is required.", nameof(text));
        if (text.Length > MaxContentLength)
            throw new ArgumentException($"Prompt content must be at most {MaxContentLength} characters long.", nameof(text));
        if (description?.Length > MaxDescriptionLength)
            throw new ArgumentException($"Prompt description must be at most {MaxDescriptionLength} characters long.", nameof(description));
    }

    private static string NormalizeLineBreaks(string text) => text.Replace("\r\n", "\n").Replace('\r', '\n');

    private static string? Blank(string? value) => string.IsNullOrWhiteSpace(value) ? null : value;
}

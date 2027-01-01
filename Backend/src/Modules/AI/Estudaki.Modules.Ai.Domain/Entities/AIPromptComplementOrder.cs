using Estudaki.Commons.Core.AI.Consultations;
using Estudaki.Commons.Core.Data;

namespace Estudaki.Modules.Ai.Domain.Entities;

/// <summary>
/// Order in which the complements of a category are sent to the AI (#49, research R3): one document per
/// consultation type and category, so that reordering is a single write. Not an <c>Entity</c>, whose id
/// must be an ObjectId.
/// </summary>
[CollectionName("ai_prompt_complement_orders")]
public sealed class AIPromptComplementOrder
{
    /// <summary><c>{ConsultationType}:{Category}</c>.</summary>
    public string Id { get; private set; } = string.Empty;

    public IReadOnlyList<string> Names { get; private set; } = [];

    /// <summary>0 while nothing was stored; incremented on every write, to refuse concurrent changes.</summary>
    public long Revision { get; private set; }

    private AIPromptComplementOrder() { }

    public static string Key(AiConsultationType type, string category) => $"{type}:{category}";

    public static AIPromptComplementOrder Empty(AiConsultationType type, string category) => new() { Id = Key(type, category) };

    public void Reorder(IReadOnlyList<string> names)
    {
        if (names.Distinct(StringComparer.Ordinal).Count() != names.Count)
            throw new ArgumentException("A complement cannot be repeated in the order.", nameof(names));

        Names = [.. names];
        Revision++;
    }

    /// <summary>The ones in <see cref="Names"/>, in that order; then the others, from the oldest.</summary>
    public IReadOnlyList<AIPrompt> Sort(IEnumerable<AIPrompt> complements)
    {
        var positions = Names.Index().ToDictionary(entry => entry.Item, entry => entry.Index);
        return [.. complements
            .OrderBy(complement => positions.GetValueOrDefault(complement.Name, int.MaxValue))
            .ThenBy(complement => complement.CreatedAt)
            .ThenBy(complement => complement.Name, StringComparer.Ordinal)];
    }
}

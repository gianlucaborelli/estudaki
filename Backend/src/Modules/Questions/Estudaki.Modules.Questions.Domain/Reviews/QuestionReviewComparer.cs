using Estudaki.Commons.Core.AI.Consultations.QuestionReview;

namespace Estudaki.Modules.Questions.Domain.Reviews;

/// <summary>
/// Builds the list of changes by comparing the question sent to the AI with the corrected one, field
/// by field and by content id, never from what the AI says it changed (FR-013). The review is about
/// form only (FR-015): changes to letters, answer key, order, number of contents, unknown ids and
/// image markers are discarded without an item.
/// </summary>
public static class QuestionReviewComparer
{
    public static IReadOnlyList<QuestionReviewItem> Compare(ReviewQuestionInput input, ReviewQuestionInput? corrected)
    {
        if (corrected is null)
            return [];

        var items = new List<QuestionReviewItem>();

        if (corrected.Statement is { } statement && statement.Id == input.Statement.Id)
            AddTextItem(items, input.Statement, statement, QuestionReviewItemKind.Statement);

        var supports = UniqueById(corrected.QuestionSupports);
        foreach (var support in input.QuestionSupports)
            if (supports.TryGetValue(support.Id, out var after))
                AddTextItem(items, support, after, QuestionReviewItemKind.Support);

        var alternatives = UniqueById(corrected.Alternatives);
        foreach (var alternative in input.Alternatives)
            if (alternatives.TryGetValue(alternative.Id, out var after))
                AddTextItem(items, alternative, after, QuestionReviewItemKind.Alternative);

        var mainArea = ReviewContentFormatter.Normalize(corrected.MainArea);
        if (mainArea.Length > 0 && mainArea != ReviewContentFormatter.Normalize(input.MainArea))
            items.Add(new QuestionReviewItem(QuestionReviewFields.MainArea, QuestionReviewItemKind.MainArea,
                ReviewContentFormatter.Normalize(input.MainArea), mainArea));

        if (corrected.SubAreas is not null)
        {
            var before = SortedSet(input.SubAreas);
            var after = SortedSet(corrected.SubAreas);
            if (!before.SequenceEqual(after, StringComparer.Ordinal))
                items.Add(new QuestionReviewItem(QuestionReviewFields.SubAreas, QuestionReviewItemKind.SubAreas, before, after));
        }

        return items
            .Select(item => WithChanges(item, input.ReviewNotes ?? []))
            .OfType<QuestionReviewItem>()
            .ToList();
    }

    /// <summary>Joins a sub-area list the way it is shown and noted.</summary>
    public static string JoinSubAreas(IEnumerable<string> subAreas) => string.Join(", ", subAreas);

    /// <summary>
    /// Splits the item into changes and hides the ones a note of the input was written for. Null when
    /// no change is left visible, or when a change would move an image marker.
    /// </summary>
    private static QuestionReviewItem? WithChanges(QuestionReviewItem item, IReadOnlyList<ReviewNote> notes)
    {
        var isText = item.Kind is QuestionReviewItemKind.Statement or QuestionReviewItemKind.Alternative
            or QuestionReviewItemKind.Support;
        var changes = item.Kind switch
        {
            QuestionReviewItemKind.SubAreas => [QuestionReviewChanges.Whole(JoinSubAreas(item.BeforeList), JoinSubAreas(item.AfterList))],
            QuestionReviewItemKind.MainArea => [QuestionReviewChanges.Whole(item.BeforeText, item.AfterText)],
            _ => QuestionReviewChanges.Split(item.BeforeText, item.AfterText)
        };

        if (isText && changes.Any(change => change.Removed.Contains(ReviewContent.ImageMarker, StringComparison.Ordinal)
                                            || change.Inserted.Contains(ReviewContent.ImageMarker, StringComparison.Ordinal)))
            return null;

        var visible = new List<QuestionReviewChange>(changes.Count);
        var hidden = new List<QuestionReviewHiddenChange>();
        foreach (var change in changes)
        {
            var note = notes.FirstOrDefault(candidate => QuestionReviewChanges.Matches(change, item.Field, candidate));
            if (note is null)
                visible.Add(change);
            else
                hidden.Add(new QuestionReviewHiddenChange(change.Removed, change.Inserted, note.Note));
        }

        if (visible.Count == 0)
            return null;

        return item with
        {
            Changes = visible,
            HiddenChanges = hidden,
            TypographyOnly = isText && QuestionReviewChanges.IsTypographyOnly(item.BeforeText, item.AfterText)
        };
    }

    /// <summary>Sub-areas compared as an ordered set: trimmed, without blanks or duplicates.</summary>
    public static IReadOnlyList<string> SortedSet(IEnumerable<string>? values)
        => (values ?? [])
            .Select(ReviewContentFormatter.Normalize)
            .Where(value => value.Length > 0)
            .Distinct(StringComparer.Ordinal)
            .Order(StringComparer.Ordinal)
            .ToList();

    private static void AddTextItem<T>(List<QuestionReviewItem> items, T before, T after, QuestionReviewItemKind kind)
        where T : ReviewContent
    {
        var original = ReviewContentFormatter.Normalize(before.Text);
        var corrected = ReviewContentFormatter.Normalize(after.Text);
        if (original == corrected)
            return;
        // Images cannot be moved, added or removed by the review.
        if (ReviewContentFormatter.CountMarkers(original) != ReviewContentFormatter.CountMarkers(corrected))
            return;

        items.Add(new QuestionReviewItem(before.Id, kind, original, corrected));
    }

    private static Dictionary<string, T> UniqueById<T>(IEnumerable<T>? contents) where T : ReviewContent
        => (contents ?? [])
            .Where(content => content is not null && !string.IsNullOrEmpty(content.Id))
            .GroupBy(content => content.Id, StringComparer.Ordinal)
            .Where(group => group.Count() == 1)
            .ToDictionary(group => group.Key, group => group.Single(), StringComparer.Ordinal);
}

using Estudaki.Commons.Core.AI.Consultations.QuestionReview;
using Estudaki.Modules.Questions.Domain.Entities;
using Estudaki.Modules.Questions.Domain.Reviews;

namespace Estudaki.Modules.Questions.Application.Reviews;

/// <summary>
/// Builds what is sent to the AI from a question and its support texts: text only, with every image
/// replaced by a marker (FR-007a). Also used to get the current form of a field when checking if a
/// review item is outdated.
/// </summary>
public static class ReviewQuestionInputMapper
{
    /// <param name="availableNotes">
    /// Review notes that may belong to the question or to its support texts; only those are sent (FR-035).
    /// </param>
    public static ReviewQuestionInput Map(Question question, IEnumerable<QuestionSupport> availableSupports,
        IEnumerable<QuestionReviewNote>? availableNotes = null)
    {
        var supportsById = availableSupports
            .Where(support => !string.IsNullOrEmpty(support.Id))
            .GroupBy(support => support.Id)
            .ToDictionary(group => group.Key, group => group.First());

        var supports = (question.QuestionSupports ?? [])
            .Distinct()
            .Select(id => supportsById.GetValueOrDefault(id))
            .OfType<QuestionSupport>()
            .Select((support, index) => Content(ReviewContent.SupportId(support.Id), support.Content, index))
            .ToList();

        var alternatives = (question.Choices ?? [])
            .Select((choice, index) =>
            {
                var formatted = ReviewContentFormatter.Format(choice.Explanation);
                return new ReviewAlternative
                {
                    Id = ReviewContent.AlternativeId(choice.Option),
                    Type = formatted.Type,
                    Text = formatted.Text,
                    Order = index,
                    Letter = choice.Option,
                    IsCorrect = choice.IsCorrect
                };
            })
            .ToList();

        return new ReviewQuestionInput
        {
            Id = question.Id,
            MainArea = question.MainArea,
            SubAreas = [.. question.SubAreas ?? []],
            Statement = Content(ReviewContent.StatementId, question.Statement, 0),
            QuestionSupports = supports,
            Alternatives = alternatives,
            ReviewNotes = NotesOf(question, availableNotes ?? [])
        };
    }

    private static List<ReviewNote> NotesOf(Question question, IEnumerable<QuestionReviewNote> notes)
    {
        var supportIds = (question.QuestionSupports ?? []).ToHashSet(StringComparer.Ordinal);
        return notes
            .Where(note => note.TargetType == ReviewNoteTarget.Question
                ? note.TargetId == question.Id
                : supportIds.Contains(note.TargetId))
            .Select(note => new ReviewNote
            {
                Field = note.Field,
                Removed = note.Removed,
                Inserted = note.Inserted,
                ContextBefore = note.ContextBefore,
                ContextAfter = note.ContextAfter,
                Note = note.Note
            })
            .ToList();
    }

    /// <summary>The value of <paramref name="field"/> in <paramref name="input"/> (text or sub-area list), or null.</summary>
    public static object? FieldValue(ReviewQuestionInput input, string field)
    {
        if (field == QuestionReviewFields.MainArea)
            return ReviewContentFormatter.Normalize(input.MainArea);
        if (field == QuestionReviewFields.SubAreas)
            return QuestionReviewComparer.SortedSet(input.SubAreas);
        if (field == input.Statement.Id)
            return ReviewContentFormatter.Normalize(input.Statement.Text);

        var content = input.QuestionSupports.Cast<ReviewContent>()
            .Concat(input.Alternatives)
            .Where(item => item.Id == field)
            .ToList();
        return content.Count == 1 ? ReviewContentFormatter.Normalize(content[0].Text) : null;
    }

    /// <summary>Same value: text compared exactly (after trimming), sub-areas as ordered sets.</summary>
    public static bool SameValue(object? left, object? right) => (left, right) switch
    {
        (string a, string b) => a == b,
        (IReadOnlyList<string> a, IReadOnlyList<string> b) => a.SequenceEqual(b, StringComparer.Ordinal),
        _ => false
    };

    private static ReviewContent Content(string id, string? html, int order)
    {
        var formatted = ReviewContentFormatter.Format(html);
        return new ReviewContent { Id = id, Type = formatted.Type, Text = formatted.Text, Order = order };
    }
}

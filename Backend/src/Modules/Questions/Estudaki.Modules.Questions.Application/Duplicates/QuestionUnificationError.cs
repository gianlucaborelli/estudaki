using Estudaki.Commons.Core.Errors;
using Estudaki.Modules.Questions.Application.Errors;
using Estudaki.Modules.Questions.Domain.Duplicates;
using Estudaki.Modules.Questions.Domain.Entities;

namespace Estudaki.Modules.Questions.Application.Duplicates;

/// <summary>Why a group of questions cannot be compared or unified (#48).</summary>
public enum QuestionUnificationError
{
    PublicNoticeNotFound,
    QuestionMissing,
    NotInPublicNotice,
    SameExam,
    ContentChanged,
    PublishedNotConfirmed,
    Outdated,
    /// <summary>The kept question has every exam, but some copies were not removed.</summary>
    Incomplete
}

public static class QuestionUnificationErrorExtensions
{
    public static ErrorDefinition ToError(this QuestionUnificationError error) => error switch
    {
        QuestionUnificationError.PublicNoticeNotFound => QuestionErrors.PublicNoticeNotFound,
        QuestionUnificationError.QuestionMissing => QuestionErrors.UnificationQuestionMissing,
        QuestionUnificationError.NotInPublicNotice => QuestionErrors.UnificationNotInPublicNotice,
        QuestionUnificationError.SameExam => QuestionErrors.UnificationSameExam,
        QuestionUnificationError.ContentChanged => QuestionErrors.UnificationContentChanged,
        QuestionUnificationError.PublishedNotConfirmed => QuestionErrors.UnificationPublishedNotConfirmed,
        QuestionUnificationError.Outdated => QuestionErrors.UnificationOutdated,
        QuestionUnificationError.Incomplete => QuestionErrors.UnificationIncomplete,
        _ => throw new ArgumentOutOfRangeException(nameof(error), error, null)
    };
}

/// <summary>Checks shared by the comparison and the unification.</summary>
internal static class QuestionGroupRules
{
    public const int MaximumQuestions = 200;

    public static bool IsObjectId(string? id) => id is { Length: 24 } && id.All(char.IsAsciiHexDigit);

    public static bool IsValidGroup(IReadOnlyCollection<string> ids)
        => ids.Count is >= 2 and <= MaximumQuestions && ids.All(IsObjectId) && ids.Distinct().Count() == ids.Count;

    public static (QuestionUnificationError Error, IReadOnlyList<string> QuestionIds)? Check(
        IReadOnlyCollection<string> requested, IReadOnlyList<Question> found, string publicNoticeId)
    {
        var missing = requested.Except(found.Select(question => question.Id)).ToList();
        if (missing.Count > 0)
            return (QuestionUnificationError.QuestionMissing, missing);

        var outside = found
            .Where(question => question.Exams.All(exam => exam.PublicNoticeId != publicNoticeId))
            .Select(question => question.Id)
            .ToList();
        if (outside.Count > 0)
            return (QuestionUnificationError.NotInPublicNotice, outside);

        return found.Where((left, index) => found.Skip(index + 1).Any(right => QuestionUnification.HaveExamConflict(left, right))).Any()
            ? (QuestionUnificationError.SameExam, [])
            : null;
    }
}

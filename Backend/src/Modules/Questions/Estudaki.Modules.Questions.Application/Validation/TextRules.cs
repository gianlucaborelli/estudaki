namespace Estudaki.Modules.Questions.Application.Validation;

internal static class TextRules
{
    /// <summary>Filled in and within the limit, when both failures have the same message.</summary>
    public static bool IsFilled(this string? value, int maximumLength)
        => !string.IsNullOrWhiteSpace(value) && value.Length <= maximumLength;
}

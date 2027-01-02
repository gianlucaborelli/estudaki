using System.Text.Json;
using FluentValidation.Results;

namespace Estudaki.Infrastructure.Crosscutting.Errors;

/// <summary>Messages by field, named as in the JSON of the request (<c>question.choices[0].explanation</c>).</summary>
public static class FieldErrors
{
    /// <summary>Name used when the error is not about a field.</summary>
    public const string Request = "request";

    public static IReadOnlyDictionary<string, string[]> From(IEnumerable<ValidationFailure> failures)
        => From(failures.Select(failure => (failure.PropertyName, failure.ErrorMessage)));

    public static IReadOnlyDictionary<string, string[]> From(IEnumerable<(string Field, string Message)> errors)
        => errors
            .GroupBy(error => Name(error.Field))
            .ToDictionary(group => group.Key, group => group.Select(error => error.Message).Distinct().ToArray());

    private static string Name(string? path)
    {
        var name = string.Join('.', (path ?? string.Empty)
            .Split('.', StringSplitOptions.RemoveEmptyEntries)
            .Where(segment => segment != "$")
            .Select(JsonNamingPolicy.CamelCase.ConvertName));
        return name.Length == 0 ? Request : name;
    }
}

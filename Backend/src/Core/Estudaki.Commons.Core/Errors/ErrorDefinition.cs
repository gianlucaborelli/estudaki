using System.Text.RegularExpressions;

namespace Estudaki.Commons.Core.Errors;

/// <summary>
/// An error the API can answer. <see cref="Code"/> is a contract with the clients and
/// <see cref="Title"/> is in English; the text for the user comes from the resources of the catalog.
/// </summary>
public sealed partial record ErrorDefinition
{
    public ErrorDefinition(string code, ErrorKind kind, string title)
    {
        if (!CodePattern().IsMatch(code))
            throw new ArgumentException($"Error code '{code}' must look like 'subject.reason'.", nameof(code));

        Code = code;
        Kind = kind;
        Title = title;
    }

    public string Code { get; }

    public ErrorKind Kind { get; }

    public string Title { get; }

    [GeneratedRegex(@"\A[a-z_]+\.[a-z_]+\z")]
    private static partial Regex CodePattern();
}

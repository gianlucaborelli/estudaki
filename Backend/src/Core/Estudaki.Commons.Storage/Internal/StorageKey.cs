using FluentValidation;

namespace Estudaki.Commons.Storage.Internal;

/// <summary>
/// Builds the bucket keys of the structured layout:
/// <c>{RootFolder}/{schemaName}/{typeName}/{id}/{chunkName}.{extension}</c>.
/// </summary>
internal static class StorageKey
{
    public static string Directory(string rootFolder, string schemaName, string typeName, string id)
    {
        var root = rootFolder.Trim('/');
        var path = $"{schemaName}/{typeName}/{id}/";
        return root.Length == 0 ? path : $"{root}/{path}";
    }

    public static string File(string rootFolder, string schemaName, string typeName, string id, string chunkName, string extension)
        => $"{Directory(rootFolder, schemaName, typeName, id)}{chunkName}.{extension.TrimStart('.')}";

    /// <summary>Normalizes a free key (no leading slash) and rejects empty or traversal keys.</summary>
    public static bool TryNormalize(string? key, out string normalized)
    {
        normalized = (key ?? string.Empty).Trim().TrimStart('/');
        return normalized.Length > 0 && !normalized.Split('/').Contains("..");
    }

    /// <summary>A key segment: not empty, no slash, no backslash and not a relative path marker.</summary>
    public static bool IsSegment(string? value)
        => !string.IsNullOrWhiteSpace(value)
           && !value.Contains('/') && !value.Contains('\\') && value != "." && value != "..";

    public static bool AreSegments(params string[] values) => values.All(IsSegment);

    public static IRuleBuilderOptions<T, string> MustBeKeySegment<T>(this IRuleBuilder<T, string> rule)
        => rule
            .NotEmpty()
            .WithMessage("{PropertyName} is required.")
            .Must(value => string.IsNullOrWhiteSpace(value) || IsSegment(value))
            .WithMessage("{PropertyName} must not contain path separators or relative path markers.");

    public static string Errors(FluentValidation.Results.ValidationResult result)
        => string.Join(", ", result.Errors.Select(error => error.ErrorMessage));
}

using Estudaki.Commons.Core.Errors;
using System.Globalization;

namespace Estudaki.Infrastructure.Crosscutting.Errors;

/// <summary>Every error of the API, from the catalogs registered by the modules.</summary>
public sealed class ApiErrorRegistry
{
    private readonly Dictionary<string, (ErrorDefinition Definition, ErrorCatalog Catalog)> _errors = [];

    public ApiErrorRegistry(IEnumerable<ErrorCatalog> catalogs)
    {
        foreach (var catalog in catalogs)
            foreach (var definition in catalog.Definitions)
                if (!_errors.TryAdd(definition.Code, (definition, catalog)))
                    throw new InvalidOperationException($"Error code '{definition.Code}' is defined more than once.");
    }

    public IReadOnlyCollection<ErrorDefinition> Definitions => _errors.Values.Select(error => error.Definition).ToList();

    /// <summary>An unknown code is a programming error.</summary>
    public ErrorDefinition Get(string code) => Find(code).Definition;

    /// <summary>The text for the user, or null when the resources do not have it.</summary>
    public string? FindText(ErrorDefinition definition, CultureInfo culture)
        => Find(definition.Code).Catalog.Resources.GetString(definition.Code, culture);

    private (ErrorDefinition Definition, ErrorCatalog Catalog) Find(string code)
        => _errors.TryGetValue(code, out var error)
            ? error
            : throw new InvalidOperationException($"Error code '{code}' is not in any registered catalog.");
}

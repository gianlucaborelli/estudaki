using System.Reflection;
using System.Resources;

namespace Estudaki.Commons.Core.Errors;

/// <summary>The errors and validation messages of a module, with their texts.</summary>
public sealed class ErrorCatalog
{
    private readonly Dictionary<string, ErrorDefinition> _definitions;

    public ErrorCatalog(ResourceManager resources, IEnumerable<ErrorDefinition> definitions, IEnumerable<LocalizedText> messages)
    {
        Resources = resources;
        _definitions = definitions.ToDictionary(definition => definition.Code);
        Messages = messages.ToList();
    }

    public ResourceManager Resources { get; }

    public IReadOnlyCollection<ErrorDefinition> Definitions => _definitions.Values;

    public IReadOnlyCollection<LocalizedText> Messages { get; }

    /// <summary>Reads the definitions and messages declared as static fields of the given classes.</summary>
    public static ErrorCatalog From(ResourceManager resources, params Type[] declarations)
    {
        var values = declarations
            .SelectMany(type => type.GetFields(BindingFlags.Public | BindingFlags.Static))
            .Select(field => field.GetValue(null))
            .ToList();
        return new ErrorCatalog(resources, values.OfType<ErrorDefinition>(), values.OfType<LocalizedText>());
    }

    public ErrorDefinition? Find(string? code) => code is null ? null : _definitions.GetValueOrDefault(code);

    /// <summary>An unknown code is a programming error.</summary>
    public ErrorDefinition Get(string code)
        => Find(code) ?? throw new InvalidOperationException($"Error code '{code}' is not defined in '{Resources.BaseName}'.");
}

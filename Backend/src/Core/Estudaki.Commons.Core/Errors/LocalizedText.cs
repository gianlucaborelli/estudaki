using System.Globalization;
using System.Resources;

namespace Estudaki.Commons.Core.Errors;

/// <summary>A text for the user, read from the resources in the language of the request.</summary>
public sealed record LocalizedText(string Key, ResourceManager Resources)
{
    /// <summary>The text in the current language, with the arguments (limits) in its format.</summary>
    public string Format(params object[] arguments)
    {
        var text = Find(CultureInfo.CurrentUICulture)
            ?? throw new MissingManifestResourceException($"Text '{Key}' not found in '{Resources.BaseName}'.");
        return arguments.Length == 0 ? text : string.Format(CultureInfo.CurrentUICulture, text, arguments);
    }

    public string? Find(CultureInfo culture) => Resources.GetString(Key, culture);
}

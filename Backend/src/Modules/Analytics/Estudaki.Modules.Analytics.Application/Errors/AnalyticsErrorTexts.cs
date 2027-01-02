using System.Resources;

namespace Estudaki.Modules.Analytics.Application.Errors;

/// <summary>Texts in <c>Errors.resx</c> (pt-BR, the fallback); another language is <c>Errors.&lt;culture&gt;.resx</c>.</summary>
internal static class AnalyticsErrorTexts
{
    public static readonly ResourceManager Resources =
        new("Estudaki.Modules.Analytics.Application.Errors.Errors", typeof(AnalyticsErrorTexts).Assembly);
}

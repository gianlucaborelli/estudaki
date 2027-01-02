using System.Resources;

namespace Estudaki.Infrastructure.Crosscutting.Errors;

/// <summary>Texts in <c>Errors.resx</c> (pt-BR, the fallback); another language is <c>Errors.&lt;culture&gt;.resx</c>.</summary>
internal static class CommonErrorTexts
{
    public static readonly ResourceManager Resources =
        new("Estudaki.Infrastructure.Crosscutting.Errors.Errors", typeof(CommonErrorTexts).Assembly);
}

using System.Resources;

namespace Estudaki.Modules.Ai.Application.Errors;

/// <summary>Texts in <c>Errors.resx</c> (pt-BR, the fallback); another language is <c>Errors.&lt;culture&gt;.resx</c>.</summary>
internal static class AiErrorTexts
{
    public static readonly ResourceManager Resources =
        new("Estudaki.Modules.Ai.Application.Errors.Errors", typeof(AiErrorTexts).Assembly);
}

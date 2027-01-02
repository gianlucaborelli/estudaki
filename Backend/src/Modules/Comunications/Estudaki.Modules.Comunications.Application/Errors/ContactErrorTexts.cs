using System.Resources;

namespace Estudaki.Modules.Comunications.Application.Errors;

/// <summary>Texts in <c>Errors.resx</c> (pt-BR, the fallback); another language is <c>Errors.&lt;culture&gt;.resx</c>.</summary>
internal static class ContactErrorTexts
{
    public static readonly ResourceManager Resources =
        new("Estudaki.Modules.Comunications.Application.Errors.Errors", typeof(ContactErrorTexts).Assembly);
}

using System.Resources;

namespace Estudaki.Modules.Questions.Application.Errors;

/// <summary>Texts in <c>Errors.resx</c> (pt-BR, the fallback); another language is <c>Errors.&lt;culture&gt;.resx</c>.</summary>
internal static class QuestionErrorTexts
{
    public static readonly ResourceManager Resources =
        new("Estudaki.Modules.Questions.Application.Errors.Errors", typeof(QuestionErrorTexts).Assembly);
}

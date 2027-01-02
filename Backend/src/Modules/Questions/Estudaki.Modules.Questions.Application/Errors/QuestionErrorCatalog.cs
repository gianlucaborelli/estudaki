using Estudaki.Commons.Core.Errors;

namespace Estudaki.Modules.Questions.Application.Errors;

public static class QuestionErrorCatalog
{
    public static readonly ErrorCatalog Instance =
        ErrorCatalog.From(QuestionErrorTexts.Resources, typeof(QuestionErrors), typeof(QuestionMessages));
}

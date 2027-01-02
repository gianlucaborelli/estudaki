using Estudaki.Commons.Core.Errors;

namespace Estudaki.Modules.Ai.Application.Errors;

public static class AiErrorCatalog
{
    public static readonly ErrorCatalog Instance =
        ErrorCatalog.From(AiErrorTexts.Resources, typeof(AiErrors), typeof(AiMessages));
}

using Estudaki.Commons.Core.Errors;

namespace Estudaki.Infrastructure.Crosscutting.Errors;

public static class CommonErrorCatalog
{
    public static readonly ErrorCatalog Instance =
        ErrorCatalog.From(CommonErrorTexts.Resources, typeof(CommonErrors), typeof(CommonMessages));
}

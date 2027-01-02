using Estudaki.Commons.Core.Errors;

namespace Estudaki.Modules.Analytics.Application.Errors;

public static class AnalyticsErrorCatalog
{
    public static readonly ErrorCatalog Instance =
        ErrorCatalog.From(AnalyticsErrorTexts.Resources, typeof(AnalyticsErrors), typeof(AnalyticsMessages));
}

using Estudaki.Commons.Core.Errors;

namespace Estudaki.Modules.Analytics.Application.Errors;

/// <summary>Errors of the usage statistics.</summary>
public static class AnalyticsErrors
{
    public static readonly ErrorDefinition InvalidPeriod =
        new("analytics.invalid_period", ErrorKind.Invalid, "The analytics period is invalid.");
}

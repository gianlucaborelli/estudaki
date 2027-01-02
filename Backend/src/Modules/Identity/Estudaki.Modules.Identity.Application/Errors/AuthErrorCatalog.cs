using Estudaki.Commons.Core.Errors;

namespace Estudaki.Modules.Identity.Application.Errors;

public static class AuthErrorCatalog
{
    public static readonly ErrorCatalog Instance =
        ErrorCatalog.From(AuthErrorTexts.Resources, typeof(AuthErrors), typeof(AuthMessages));
}

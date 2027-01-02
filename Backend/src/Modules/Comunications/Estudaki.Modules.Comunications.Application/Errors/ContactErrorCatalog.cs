using Estudaki.Commons.Core.Errors;

namespace Estudaki.Modules.Comunications.Application.Errors;

public static class ContactErrorCatalog
{
    public static readonly ErrorCatalog Instance =
        ErrorCatalog.From(ContactErrorTexts.Resources, typeof(ContactMessages));
}

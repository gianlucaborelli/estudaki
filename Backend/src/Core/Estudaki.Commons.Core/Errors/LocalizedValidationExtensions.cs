using FluentValidation;

namespace Estudaki.Commons.Core.Errors;

public static class LocalizedValidationExtensions
{
    /// <summary>Message of the rule just before, resolved on validation in the language of the request.</summary>
    public static IRuleBuilderOptions<T, TProperty> WithLocalizedMessage<T, TProperty>(
        this IRuleBuilderOptions<T, TProperty> rule, LocalizedText text, params object[] arguments)
        => rule.WithMessage(_ => text.Format(arguments));
}

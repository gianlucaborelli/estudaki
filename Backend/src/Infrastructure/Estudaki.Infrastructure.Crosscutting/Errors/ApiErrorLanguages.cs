using System.Globalization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Localization;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Primitives;

namespace Estudaki.Infrastructure.Crosscutting.Errors;

/// <summary>
/// Languages of the error texts. To add one, create <c>Errors.&lt;culture&gt;.resx</c> in each module and
/// put its name in <see cref="Supported"/>.
/// </summary>
public sealed class ApiErrorLanguages
{
    public const string Default = "pt-BR";

    public static readonly CultureInfo DefaultCulture = CultureInfo.GetCultureInfo(Default);

    public IList<string> Supported { get; } = [Default];
}

/// <summary>
/// The language of the request, from <c>Accept-Language</c>. Only the texts change: the formats of numbers
/// and dates (<see cref="CultureInfo.CurrentCulture"/>) stay invariant.
/// </summary>
internal sealed class AcceptLanguageCultureProvider : RequestCultureProvider
{
    public override Task<ProviderCultureResult?> DetermineProviderCultureResult(HttpContext httpContext)
    {
        var supported = Options!.SupportedUICultures!;
        var requested = httpContext.Request.GetTypedHeaders().AcceptLanguage
            .Where(language => language.Quality is not 0)
            .OrderByDescending(language => language.Quality ?? 1);

        foreach (var language in requested)
        {
            var name = language.Value.ToString();
            var match = supported.FirstOrDefault(culture => culture.Name.Equals(name, StringComparison.OrdinalIgnoreCase))
                // Another variant of a supported language (pt-PT, pt) is closer than the next preference.
                ?? supported.FirstOrDefault(culture => culture.TwoLetterISOLanguageName.Equals(
                    name.Split('-')[0], StringComparison.OrdinalIgnoreCase));
            if (match is not null)
                return Task.FromResult<ProviderCultureResult?>(
                    new ProviderCultureResult(new StringSegment(CultureInfo.InvariantCulture.Name), new StringSegment(match.Name)));
        }

        return NullProviderCultureResult;
    }
}

internal sealed class ConfigureRequestLocalization(IOptions<ApiErrorLanguages> languages) : IConfigureOptions<RequestLocalizationOptions>
{
    public void Configure(RequestLocalizationOptions options)
    {
        options.DefaultRequestCulture = new RequestCulture(CultureInfo.InvariantCulture, ApiErrorLanguages.DefaultCulture);
        options.SupportedCultures = [CultureInfo.InvariantCulture];
        options.SupportedUICultures = languages.Value.Supported.Select(CultureInfo.GetCultureInfo).ToList();
        options.RequestCultureProviders = [new AcceptLanguageCultureProvider { Options = options }];
    }
}

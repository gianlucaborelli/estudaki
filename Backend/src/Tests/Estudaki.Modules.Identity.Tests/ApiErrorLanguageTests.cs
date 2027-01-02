using System.Globalization;
using System.Resources;
using System.Text.Json;
using Estudaki.Commons.Core.CQRS;
using Estudaki.Commons.Core.Errors;
using Estudaki.Infrastructure.Crosscutting.Errors;
using FluentValidation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace Estudaki.Modules.Identity.Tests;

/// <summary>Issue #3 (US6): a new language needs only its texts and its name in the list.</summary>
public sealed class ApiErrorLanguageTests
{
    /// <summary>Texts of a module that already has a second language.</summary>
    private sealed class TwoLanguages : ResourceManager
    {
        public override string? GetString(string name, CultureInfo? culture)
            => culture?.TwoLetterISOLanguageName == "es" ? "ES:{0}" : "PT:{0}";
    }

    private static readonly TwoLanguages Resources = new();
    private static readonly ErrorDefinition Error = new("test.failed", ErrorKind.Conflict, "Test failed.");
    private static readonly LocalizedText Text = new("Validation.Limit", Resources);

    private sealed record Form(string? Name);

    private sealed class FormValidator : AbstractValidator<Form>
    {
        public FormValidator() => RuleFor(x => x.Name).NotEmpty().WithLocalizedMessage(Text, 10);
    }

    private static ApiErrorHost Api(bool withSpanish) => new(
        routes =>
        {
            routes.MapGet("/error", context => context.RequestServices.GetRequiredService<ApiProblemWriter>().WriteAsync(context, Error));
            routes.MapGet("/validation", async _ => await new FormValidator().ValidateAndThrowAsync(new Form(null)));
            routes.MapGet("/culture", () => $"{CultureInfo.CurrentCulture.Name}|{1.5}");
        },
        services =>
        {
            services.AddSingleton(new ErrorCatalog(Resources, [Error], [Text]));
            if (withSpanish)
                services.Configure<ApiErrorLanguages>(languages => languages.Supported.Add("es"));
        });

    private static async Task AssertLanguage(ApiErrorHost api, string? requested, string language, string prefix)
    {
        var (error, problem) = await api.SendAsync(HttpMethod.Get, "/error", language: requested);
        Assert.Equal([language], error.Content.Headers.ContentLanguage);
        Assert.StartsWith(prefix, problem.GetProperty("detail").GetString());

        var (_, validation) = await api.SendAsync(HttpMethod.Get, "/validation", language: requested);
        Assert.Equal($"{prefix}:10", validation.GetProperty("errors").GetProperty("name")[0].GetString());
    }

    [Theory]
    [InlineData("pt-BR")]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("@@;;q=x")]
    [InlineData("*")]
    [InlineData("fr-FR, de;q=0.5")]
    [InlineData("pt-PT")]
    [InlineData("es, pt-BR;q=0.5")]
    public async Task Portuguese_is_the_answer_while_it_is_the_only_language(string? requested)
    {
        using var api = Api(withSpanish: false);

        await AssertLanguage(api, requested, "pt-BR", "PT");
    }

    [Theory]
    [InlineData("es", "es", "ES")]
    [InlineData("es-MX", "es", "ES")]
    [InlineData("pt-BR;q=0.5, es;q=0.9", "es", "ES")]
    [InlineData("es;q=0.2, pt-BR", "pt-BR", "PT")]
    [InlineData("pt-PT, es;q=0.9", "pt-BR", "PT")]
    [InlineData("es;q=0, fr", "pt-BR", "PT")]
    [InlineData("fr, es;q=0.1", "es", "ES")]
    public async Task A_second_language_is_negotiated(string requested, string language, string prefix)
    {
        using var api = Api(withSpanish: true);

        await AssertLanguage(api, requested, language, prefix);
    }

    [Fact]
    public async Task Formats_do_not_change_with_the_language()
    {
        using var api = Api(withSpanish: true);
        var request = new HttpRequestMessage(HttpMethod.Get, "/culture");
        request.Headers.Add("Accept-Language", "es");

        Assert.Equal("|1.5", await (await api.Client.SendAsync(request)).Content.ReadAsStringAsync());
    }
}

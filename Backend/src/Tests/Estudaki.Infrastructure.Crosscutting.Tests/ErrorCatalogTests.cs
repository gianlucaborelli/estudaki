using System.Collections;
using System.Globalization;
using System.Resources;
using Estudaki.Commons.Core.Errors;
using Estudaki.Infrastructure.Crosscutting.Errors;
using Xunit;

namespace Estudaki.Infrastructure.Crosscutting.Tests;

public class ErrorCatalogTests
{
    private static ErrorCatalog Catalog(params string[] codes)
        => new(CommonErrorCatalog.Instance.Resources, codes.Select(code => new ErrorDefinition(code, ErrorKind.Invalid, "Title")), []);

    [Fact]
    public void A_repeated_code_is_refused()
        => Assert.Throws<InvalidOperationException>(() => new ApiErrorRegistry([Catalog("a.b"), Catalog("a.b")]));

    [Fact]
    public void An_unknown_code_is_a_programming_error()
    {
        Assert.Throws<InvalidOperationException>(() => new ApiErrorRegistry([Catalog("a.b")]).Get("a.c"));
        Assert.Throws<InvalidOperationException>(() => Catalog("a.b").Get("a.c"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("question")]
    [InlineData("Question.NotFound")]
    [InlineData("question.not.found")]
    [InlineData("question.not_found\n")]
    public void A_malformed_code_is_refused(string code)
        => Assert.Throws<ArgumentException>(() => new ErrorDefinition(code, ErrorKind.NotFound, "Title"));

    [Fact]
    public void Every_module_registers_its_catalog()
        => Assert.Equal(6, ApiErrorCatalogs.All.Count);

    /// <summary>FR-015: no definition or message without a text, and no text left behind.</summary>
    [Fact]
    public void Texts_and_declarations_match()
    {
        foreach (var catalog in ApiErrorCatalogs.All)
        {
            var declared = catalog.Definitions.Select(definition => definition.Code)
                .Concat(catalog.Messages.Select(message => message.Key)).Order(StringComparer.Ordinal);
            var texts = Texts(catalog.Resources);

            Assert.Equal(declared, texts.Keys.Order(StringComparer.Ordinal));
            Assert.All(texts, text => Assert.False(string.IsNullOrWhiteSpace(text.Value), text.Key));
        }
    }

    private static Dictionary<string, string?> Texts(ResourceManager resources)
        => resources.GetResourceSet(CultureInfo.InvariantCulture, createIfNotExists: true, tryParents: true)!
            .Cast<DictionaryEntry>().ToDictionary(entry => (string)entry.Key, entry => entry.Value as string);
}

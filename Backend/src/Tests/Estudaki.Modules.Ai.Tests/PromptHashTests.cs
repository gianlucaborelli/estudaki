using Estudaki.Modules.Ai.Domain.Entities;

namespace Estudaki.Modules.Ai.Tests;

public class PromptHashTests
{
    [Fact]
    public void Hashes_the_utf8_text_as_lowercase_sha256()
        => Assert.Equal("ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad", PromptHash.Compute("abc"));

    [Fact]
    public void Line_breaks_change_the_hash()
        => Assert.NotEqual(PromptHash.Compute("a\nb"), PromptHash.Compute("a\r\nb"));
}

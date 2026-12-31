using Estudaki.Modules.Questions.Domain.Duplicates;

namespace Estudaki.Modules.Questions.Tests;

public class AlternativeMatcherTests
{
    private static List<(int?, int?)> Match(string[] reference, string[] other)
        => AlternativeMatcher.Match(reference, other).Select(pair => (pair.Reference, pair.Other)).ToList();

    [Fact]
    public void Pairs_reordered_alternatives_even_with_reading_errors()
    {
        string[] reference = ["São direitos sociais a educação", "O lazer não é um direito", "A moradia depende de lei"];
        string[] other = ["A moradla depende de Iei", "Sãodireitos sociais a educação", "O lazer nao é um direito"];

        Assert.Equal([(0, 1), (1, 2), (2, 0)], Match(reference, other));
        Assert.True(AlternativeMatcher.OrderDiffers(AlternativeMatcher.Match(reference, other)));
    }

    [Fact]
    public void An_alternative_without_a_counterpart_stays_alone()
    {
        string[] reference = ["primeira alternativa", "segunda alternativa longa", "terceira opção"];
        string[] other = ["segunda alternativa longa", "terceira opção"];

        var pairs = AlternativeMatcher.Match(reference, other);

        Assert.Equal([(0, null), (1, 0), (2, 1)], pairs.Select(pair => (pair.Reference, pair.Other)));
        // A missing alternative shifts the letters, but the order is the same.
        Assert.False(AlternativeMatcher.OrderDiffers(pairs));
    }

    [Fact]
    public void Extra_alternatives_come_last()
        => Assert.Equal([(0, 0), (null, 1)], Match(["primeira alternativa"], ["primeira alternativa", "outra coisa"]));

    [Fact]
    public void Different_texts_in_the_same_position_are_paired()
        => Assert.Equal([(0, 0), (1, 1)], Match(["15", "27"], ["16", "27"]));
}

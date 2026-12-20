using Estudaki.Commons.Core.AI.Consultations.QuestionReview;
using Estudaki.Modules.Questions.Domain.Reviews;

namespace Estudaki.Modules.Questions.Tests;

/// <summary>Splitting a review item into changes (FR-013a) and the typography labels (FR-014a).</summary>
public class QuestionReviewChangesTests
{
    private const string Before =
        "por meio da união de esforços com os o países da União Européia, permita à economia alemã concorrer em melhores condições com países de fora da UniãoEuropéia.";
    private const string After =
        "por meio da união de esforços com os países da União Européia, permita à economia alemã concorrer em melhores condições com países de fora da União Européia.";

    [Fact]
    public void Each_correction_of_a_field_is_a_separate_change()
    {
        var changes = QuestionReviewChanges.Split(Before, After);

        Assert.Equal(2, changes.Count);
        Assert.Equal("o", changes[0].Removed.Trim());
        Assert.Equal(string.Empty, changes[0].Inserted.Trim());
        Assert.Equal("UniãoEuropéia", changes[1].Removed);
        Assert.Equal("União Européia", changes[1].Inserted);
        Assert.True(changes[0].Start < changes[1].Start);
    }

    [Fact]
    public void Applying_all_none_or_some_changes_gives_the_expected_text()
    {
        var changes = QuestionReviewChanges.Split(Before, After);

        Assert.Equal(After, QuestionReviewChanges.Apply(Before, changes, changes.Select(change => change.Id).ToHashSet()));
        Assert.Equal(Before, QuestionReviewChanges.Apply(Before, changes, new HashSet<string>()));
        Assert.Equal(
            "por meio da união de esforços com os o países da União Européia, permita à economia alemã concorrer em melhores condições com países de fora da União Européia.",
            QuestionReviewChanges.Apply(Before, changes, new HashSet<string> { changes[1].Id }));
    }

    [Fact]
    public void Change_ids_are_stable_and_unique_in_the_field()
    {
        var first = QuestionReviewChanges.Split(Before, After);
        var second = QuestionReviewChanges.Split(Before, After);

        Assert.Equal(first.Select(change => change.Id), second.Select(change => change.Id));
        Assert.Equal(first.Count, first.Select(change => change.Id).Distinct().Count());
    }

    [Fact]
    public void Words_changed_side_by_side_are_one_change()
    {
        var changes = QuestionReviewChanges.Split("<p>o gato preto correu</p>", "<p>o cão branco correu</p>");

        var change = Assert.Single(changes);
        Assert.Equal("gato preto", change.Removed);
        Assert.Equal("cão branco", change.Inserted);
    }

    [Fact]
    public void The_context_comes_from_the_text_before()
    {
        var change = QuestionReviewChanges.Split(Before, After)[0];

        Assert.EndsWith("com os", change.ContextBefore.TrimEnd());
        Assert.StartsWith("países", change.ContextAfter.TrimStart());
    }

    [Fact]
    public void Image_markers_are_kept_untouched()
    {
        var before = "<p>Veja [imagem] o grafico</p>";
        var after = "<p>Veja [imagem] o gráfico</p>";

        var changes = QuestionReviewChanges.Split(before, after);

        var change = Assert.Single(changes);
        Assert.Equal("grafico", change.Removed);
        Assert.Equal(after, QuestionReviewChanges.Apply(before, changes, changes.Select(c => c.Id).ToHashSet()));
    }

    [Theory]
    [InlineData("o texto \"A Lagoa\u201D", "o texto \"A Lagoa\"", "curly-double-quote>straight-double-quote")]
    [InlineData("o d\u2019\u00E1gua", "o d'\u00E1gua", "curly-single-quote>straight-single-quote")]
    [InlineData("anos 1990\u20132000", "anos 1990-2000", "en-dash>hyphen")]
    [InlineData("um \u2014 dois", "um - dois", "em-dash>hyphen")]
    [InlineData("um\u00A0dois", "um dois", "nbsp>space")]
    [InlineData("um&nbsp;dois", "um dois", "nbsp>space")]
    [InlineData("um  dois", "um dois", "double-space>space")]
    [InlineData("um\ndois", "um dois", "line-break>space")]
    [InlineData("caf\u0065\u0301", "caf\u00E9", "unicode-normalization")]
    public void Lookalike_characters_get_a_label(string before, string after, string label)
    {
        var change = Assert.Single(QuestionReviewChanges.Split(before, after));

        Assert.Contains(label, change.Labels);
        Assert.True(QuestionReviewChanges.IsTypographyOnly(before, after));
    }

    [Fact]
    public void A_real_correction_has_no_label_and_is_not_typography_only()
    {
        var change = Assert.Single(QuestionReviewChanges.Split("o grafico", "o gráfico"));

        Assert.Empty(change.Labels);
        Assert.False(QuestionReviewChanges.IsTypographyOnly("o grafico", "o gráfico"));
    }

    [Fact]
    public void A_whole_value_is_a_single_change()
    {
        var change = QuestionReviewChanges.Whole("Direito Penal", "Direito Constitucional");

        Assert.Equal("Direito Penal", change.Removed);
        Assert.Equal("Direito Constitucional", change.Inserted);
        Assert.Equal(change.Id, QuestionReviewChanges.Whole("Direito Penal", "Direito Constitucional").Id);
    }
}

/// <summary>Changes hidden by a review note (FR-036) and the items they produce.</summary>
public class QuestionReviewHiddenChangesTests
{
    private static ReviewQuestionInput Input(string alternativeE, List<ReviewNote>? notes = null) => new()
    {
        Id = "q1",
        MainArea = "Geografia",
        SubAreas = ["Europa"],
        Statement = new ReviewContent { Id = ReviewContent.StatementId, Text = "<p>Enunciado</p>" },
        Alternatives = [new ReviewAlternative { Id = "alternative:E", Letter = "E", Text = alternativeE }],
        ReviewNotes = notes ?? []
    };

    private const string Before = "esforços com os o países da UniãoEuropéia.";
    private const string After = "esforços com os países da União Européia.";

    private static ReviewNote NoteFor(QuestionReviewChange change, string field = "alternative:E") => new()
    {
        Field = field,
        Removed = change.Removed,
        Inserted = change.Inserted,
        ContextBefore = change.ContextBefore,
        ContextAfter = change.ContextAfter,
        Note = "Está assim no caderno oficial."
    };

    [Fact]
    public void A_change_that_matches_a_note_of_the_input_is_hidden()
    {
        var removal = QuestionReviewChanges.Split(Before, After)[0];

        var item = Assert.Single(QuestionReviewComparer.Compare(Input(Before, [NoteFor(removal)]), Input(After)));

        var visible = Assert.Single(item.Changes);
        Assert.Equal("UniãoEuropéia", visible.Removed);
        var hidden = Assert.Single(item.HiddenChanges);
        Assert.Equal("Está assim no caderno oficial.", hidden.Note);
        Assert.Equal(removal.Removed, hidden.Removed);
    }

    [Fact]
    public void The_same_change_in_another_context_is_not_hidden()
    {
        var removal = QuestionReviewChanges.Split(Before, After)[0];
        var note = NoteFor(removal);
        note.ContextBefore = "outro contexto ";

        var item = Assert.Single(QuestionReviewComparer.Compare(Input(Before, [note]), Input(After)));

        Assert.Equal(2, item.Changes.Count);
        Assert.Empty(item.HiddenChanges);
    }

    [Fact]
    public void A_note_of_another_field_does_not_hide_the_change()
    {
        var removal = QuestionReviewChanges.Split(Before, After)[0];

        var item = Assert.Single(QuestionReviewComparer.Compare(Input(Before, [NoteFor(removal, "statement")]), Input(After)));

        Assert.Equal(2, item.Changes.Count);
    }

    [Fact]
    public void An_item_without_visible_changes_is_not_listed()
    {
        var changes = QuestionReviewChanges.Split(Before, After);

        var items = QuestionReviewComparer.Compare(Input(Before, changes.Select(change => NoteFor(change)).ToList()), Input(After));

        Assert.Empty(items);
    }

    [Fact]
    public void Text_items_carry_their_changes_and_the_typography_flag()
    {
        var item = Assert.Single(QuestionReviewComparer.Compare(
            Input("o texto \"A Lagoa\u201D"), Input("o texto \"A Lagoa\"")));

        Assert.True(item.TypographyOnly);
        Assert.Single(item.Changes);
    }

    [Fact]
    public void Area_items_have_one_change_with_the_whole_value()
    {
        var corrected = Input(Before);
        corrected.MainArea = "História";
        corrected.SubAreas = ["Europa", "Alemanha"];

        var items = QuestionReviewComparer.Compare(Input(Before), corrected);

        var mainArea = Assert.Single(items, item => item.Field == "mainArea");
        var change = Assert.Single(mainArea.Changes);
        Assert.Equal("Geografia", change.Removed);
        Assert.Equal("História", change.Inserted);
        var subAreas = Assert.Single(Assert.Single(items, item => item.Field == "subAreas").Changes);
        Assert.Equal("Europa", subAreas.Removed);
        Assert.Equal("Alemanha, Europa", subAreas.Inserted);
    }
}

using Estudaki.Commons.Core.AI.Consultations.QuestionReview;
using Estudaki.Modules.Questions.Domain.Reviews;

namespace Estudaki.Modules.Questions.Tests;

public class QuestionReviewComparerTests
{
    private static ReviewQuestionInput Input() => new()
    {
        Id = "q1",
        MainArea = "Direito Penal",
        SubAreas = ["Penas", "Crimes"],
        Statement = new ReviewContent { Id = "statement", Text = "<p>Qual é a pena?</p>" },
        QuestionSupports =
        [
            new ReviewContent { Id = "support:s1", Text = "<p>Texto de apoio [imagem]</p>", Order = 0 }
        ],
        Alternatives =
        [
            new ReviewAlternative { Id = "alternative:A", Letter = "A", IsCorrect = true, Text = "Reclusão", Order = 0 },
            new ReviewAlternative { Id = "alternative:B", Letter = "B", IsCorrect = false, Text = "Detensão", Order = 1 }
        ]
    };

    [Fact]
    public void Identical_question_has_no_items()
    {
        Assert.Empty(QuestionReviewComparer.Compare(Input(), Input()));
        Assert.Empty(QuestionReviewComparer.Compare(Input(), null));
    }

    [Fact]
    public void One_item_per_changed_field_with_before_and_after()
    {
        var corrected = Input();
        corrected.Statement.Text = "  <p>Qual é a pena?</p>\n";
        corrected.Alternatives[1].Text = "Detenção";
        corrected.QuestionSupports[0].Text = "<p>Texto de apoio corrigido [imagem]</p>";
        corrected.MainArea = "Direito Processual Penal";

        var items = QuestionReviewComparer.Compare(Input(), corrected);

        Assert.Equal(3, items.Count);
        var alternative = Assert.Single(items, item => item.Field == "alternative:B");
        Assert.Equal(QuestionReviewItemKind.Alternative, alternative.Kind);
        Assert.Equal("Detensão", alternative.Before);
        Assert.Equal("Detenção", alternative.After);
        var support = Assert.Single(items, item => item.Kind == QuestionReviewItemKind.Support);
        Assert.Equal("support:s1", support.Field);
        var mainArea = Assert.Single(items, item => item.Field == "mainArea");
        Assert.Equal("Direito Penal", mainArea.Before);
        Assert.Equal("Direito Processual Penal", mainArea.After);
        Assert.DoesNotContain(items, item => item.Field == "statement");
    }

    [Fact]
    public void Answer_key_letters_order_and_structure_changes_are_discarded()
    {
        var corrected = Input();
        corrected.Alternatives[0].IsCorrect = false;
        corrected.Alternatives[1].IsCorrect = true;
        corrected.Alternatives[0].Letter = "Z";
        corrected.Alternatives.Reverse();
        corrected.Alternatives.Add(new ReviewAlternative { Id = "alternative:C", Letter = "C", Text = "Nova" });
        corrected.QuestionSupports.Add(new ReviewContent { Id = "support:unknown", Text = "Novo apoio" });
        corrected.QuestionSupports[0].Text = "<p>Texto de apoio sem imagem</p>";
        corrected.Statement.Text = "<p>Qual é a pena? [imagem]</p>";

        Assert.Empty(QuestionReviewComparer.Compare(Input(), corrected));
    }

    [Fact]
    public void Content_ids_decide_the_match_not_the_position()
    {
        var corrected = Input();
        corrected.Alternatives.Reverse();
        corrected.Alternatives[0].Text = "Detenção";

        var item = Assert.Single(QuestionReviewComparer.Compare(Input(), corrected));

        Assert.Equal("alternative:B", item.Field);
    }

    [Fact]
    public void Statement_with_another_id_or_duplicated_ids_are_ignored()
    {
        var corrected = Input();
        corrected.Statement = new ReviewContent { Id = "other", Text = "x" };
        corrected.Alternatives.Add(new ReviewAlternative { Id = "alternative:A", Letter = "A", Text = "Outro" });
        corrected.Alternatives[0].Text = "Reclusão corrigida";

        Assert.Empty(QuestionReviewComparer.Compare(Input(), corrected));
    }

    [Fact]
    public void Sub_areas_are_one_item_compared_as_an_ordered_set()
    {
        var sameSet = Input();
        sameSet.SubAreas = ["Crimes", " Penas", "Penas"];
        Assert.Empty(QuestionReviewComparer.Compare(Input(), sameSet));

        var corrected = Input();
        corrected.SubAreas = ["Penas", "Crimes", "Execução"];
        var item = Assert.Single(QuestionReviewComparer.Compare(Input(), corrected));

        Assert.Equal("subAreas", item.Field);
        Assert.Equal(QuestionReviewItemKind.SubAreas, item.Kind);
        Assert.Equal(["Crimes", "Penas"], item.BeforeList);
        Assert.Equal(["Crimes", "Execução", "Penas"], item.AfterList);
    }

    [Fact]
    public void Blank_main_area_from_the_ai_is_discarded()
    {
        var corrected = Input();
        corrected.MainArea = " ";

        Assert.Empty(QuestionReviewComparer.Compare(Input(), corrected));
    }
}

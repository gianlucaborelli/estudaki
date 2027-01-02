using Estudaki.Infrastructure.Crosscutting.Errors;
using Estudaki.Modules.Questions.Application.Commands;
using Estudaki.Modules.Questions.Application.DTOs;
using Estudaki.Modules.Questions.Domain.ValueObjects;
using FluentValidation.Results;

namespace Estudaki.Modules.Questions.Tests;

/// <summary>FR-030: the API checks the least a question and a support text need.</summary>
public class QuestionContentValidationTests
{
    private const string Formula = """<p><span class="ql-formula" data-value="x^2"><span></span></span></p>""";

    private static QuestionDto Valid() => new()
    {
        PublicNoticeId = "n", ExamId = "e", QuestionNumber = 1, Statement = "<p>Text</p>",
        Choices = [new Choice { Option = "A", Explanation = "<p>1</p>" }]
    };

    /// <summary>The names of the fields as sent to the clients, the same when creating and updating.</summary>
    private static string[] Fields(QuestionDto? dto)
    {
        var created = new AddNewQuestionIntoExamCommandValidator().Validate(new CreateQuestionCommand(dto!));
        var updated = new UpdateQuestionCommandValidator().Validate(new UpdateQuestionCommand(dto!));
        Assert.Equal(Fields(created), Fields(updated));
        return Fields(created);
    }

    private static string[] Fields(ValidationResult result) => [.. FieldErrors.From(result.Errors).Keys];

    [Fact]
    public void A_complete_question_is_valid() => Assert.Empty(Fields(Valid()));

    [Fact]
    public void A_missing_question_is_a_validation_error() => Assert.Equal(["question"], Fields((QuestionDto?)null));

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void The_number_must_be_positive(int number)
    {
        var dto = Valid();
        dto.QuestionNumber = number;
        Assert.Equal(["question.questionNumber"], Fields(dto));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("  ")]
    [InlineData("<p><br></p>")]
    [InlineData("<p>&nbsp;</p>")]
    [InlineData("<p>\uFEFF</p>")]
    public void Markup_without_content_is_empty(string? html)
    {
        var dto = Valid();
        dto.Statement = html;
        Assert.Equal(["question.statement"], Fields(dto));

        dto = Valid();
        dto.Choices![0].Explanation = html!;
        Assert.Equal(["question.choices[0].explanation"], Fields(dto));

        Assert.Equal(["questionSupportDto.content"], Fields(new CreateQuestionSupportCommandValidator()
            .Validate(new CreateQuestionSupportCommand(new QuestionSupportDto { Content = html }, "n"))));
        Assert.Equal(["questionSupport.content"], Fields(new UpdateQuestionSupportCommandValidator()
            .Validate(new UpdateQuestionSupportCommand(new QuestionSupportDto { Id = "s", Content = html }))));
    }

    [Theory]
    [InlineData("<p><img src=\"https://cdn/x.png\"></p>")]
    [InlineData(Formula)]
    public void An_image_or_a_formula_is_content(string html)
    {
        var dto = Valid();
        dto.Statement = html;
        dto.Choices![0].Explanation = html;
        Assert.Empty(Fields(dto));
    }

    [Fact]
    public void Questions_without_choices_type_or_area_are_accepted()
    {
        var dto = Valid();
        dto.Choices = null;
        Assert.Empty(Fields(dto));
    }

    [Fact]
    public void A_missing_support_is_a_validation_error()
    {
        Assert.Equal(["questionSupportDto"], Fields(new CreateQuestionSupportCommandValidator()
            .Validate(new CreateQuestionSupportCommand(null!, "n"))));
        Assert.Equal(["questionSupport"], Fields(new UpdateQuestionSupportCommandValidator()
            .Validate(new UpdateQuestionSupportCommand(null!))));
    }
}

using Estudaki.Modules.Questions.Application.Commands;
using Estudaki.Modules.Questions.Application.Commands.Reviews.RequestPublicNoticeReview;
using Estudaki.Modules.Questions.Application.Commands.Reviews.RequestQuestionReview;
using Estudaki.Modules.Questions.Application.Queries.GetDuplicateQuestionGroups;
using Estudaki.Modules.Questions.Domain.Entities;
using Estudaki.Modules.Questions.Domain.ValueObjects;
using FluentValidation.Results;
using Microsoft.AspNetCore.Http;

namespace Estudaki.Modules.Questions.Tests;

/// <summary>Issue #3: validation messages are for the user, in Portuguese and with the limits.</summary>
public class ValidationMessagesTests
{
    private static string[] Messages(ValidationResult result) => [.. result.Errors.Select(error => error.ErrorMessage)];

    [Fact]
    public void Limits_are_in_the_message()
    {
        var file = new FormFile(Stream.Null, 0, UploadQuestionImagesCommandValidator.MaxBytes + 1, "file", "file");

        Assert.Equal(["A imagem deve ter no máximo 5 MB."],
            Messages(new UploadQuestionImagesCommandValidator().Validate(new UploadQuestionImagesCommand(file, "n"))));
        Assert.Equal(["O nome da área deve ter no máximo 120 caracteres."],
            Messages(new CreateAreaCommandValidator().Validate(new CreateAreaCommand(new string('a', 121), AreaType.Area))));
        Assert.Equal(["A semelhança mínima deve ser uma destas: 75, 80, 85, 90, 95."],
            Messages(new GetDuplicateQuestionGroupsQueryValidator().Validate(new GetDuplicateQuestionGroupsQuery("n", 77))));
    }

    [Fact]
    public void Blank_and_too_long_have_one_message()
    {
        Assert.Equal(["Informe a questão."],
            Messages(new RequestQuestionReviewCommandValidator().Validate(new RequestQuestionReviewCommand("", "ana"))));
        Assert.Equal(["Informe a questão."],
            Messages(new RequestQuestionReviewCommandValidator().Validate(new RequestQuestionReviewCommand(new string('a', 65), "ana"))));
        Assert.Contains("O edital informado é inválido.", Messages(new RequestPublicNoticeReviewCommandValidator()
            .Validate(new RequestPublicNoticeReviewCommand("x", "ana", false))));
    }
}

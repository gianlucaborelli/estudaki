using Estudaki.Modules.Ai.Domain.Entities;
using Estudaki.Modules.Questions.Domain.Entities;
using Estudaki.Modules.Questions.Domain.Extensions;
using Estudaki.Modules.Questions.Domain.ValueObjects;

namespace Estudaki.Modules.Questions.Tests;

/// <summary>Issue #9 (principle IV): unit tests for the domain rules.</summary>
public class DomainRulesTests
{
    private static PublicNotice Notice() => new()
    {
        Id = "notice",
        Year = 2024,
        ExaminerOrganization = "INEP",
        ContractingOrganization = "MEC",
        ExamCategory = ExamCategories.PublicServiceExam
    };

    private static Exam Exam() => new()
    {
        Id = "exam",
        Phase = "1",
        Position = "Analyst",
        Area = "Languages",
        EducationLevel = EducationLevels.HighSchool,
        ExamBookletUrl = "booklet.pdf",
        AnswerKeyUrl = "answers.pdf"
    };

    [Theory]
    [InlineData(false, null, false)]
    [InlineData(false, true, true)]
    [InlineData(false, false, false)]
    [InlineData(true, null, true)]
    [InlineData(true, true, true)]
    [InlineData(true, false, false)]
    public void TheReviewedMarkChangesOnlyWhenAsked(bool before, bool? reviewed, bool expected)
    {
        var question = new Question { IsReviewed = before };

        question.ApplyReview(reviewed);

        Assert.Equal(expected, question.IsReviewed);
    }

    [Fact]
    public void NewPromptIsActiveAndStampedWithCreationTime()
    {
        var prompt = new AIPrompt("review-question", "content", "description");

        Assert.True(prompt.IsActive);
        Assert.NotEqual(default, prompt.CreatedAt);
        Assert.Null(prompt.UpdatedAt);
    }

    [Fact]
    public void UpdatingPromptKeepsTheDescriptionWhenNoneIsGiven()
    {
        var prompt = new AIPrompt("review-question", "old", "description");

        prompt.UpdateContent("new");

        Assert.Equal("new", prompt.Content);
        Assert.Equal("description", prompt.Description);
        Assert.NotNull(prompt.UpdatedAt);
    }

    [Fact]
    public void PromptCanBeDeactivatedAndActivated()
    {
        var prompt = new AIPrompt("review-question", "content");

        prompt.Deactivate();
        Assert.False(prompt.IsActive);

        prompt.Activate();
        Assert.True(prompt.IsActive);
    }

    [Fact]
    public void AreaIsCreatedWithAShortIdAndItsTypeName()
    {
        var area = Area.Create("Mathematics", AreaType.SubArea);

        Assert.Equal(10, area.Id.Length);
        Assert.Equal("Mathematics", area.Name);
        Assert.Equal("SubArea", area.Type);
    }

    [Fact]
    public void QuestionExamCopiesTheExamAndThePublicNotice()
    {
        var questionExam = QuestionExam.Create(Exam(), Notice());

        Assert.Equal("exam", questionExam.ExamId);
        Assert.Equal("exam", questionExam.SourceExamId);
        Assert.Equal("notice", questionExam.PublicNoticeId);
        Assert.Equal(0, questionExam.QuestionNumber);
        Assert.Equal(2024, questionExam.Year);
        Assert.Equal("INEP", questionExam.ExaminerOrganization);
        Assert.Equal("MEC", questionExam.ContractingOrganization);
        Assert.Equal("Analyst", questionExam.Position);
        Assert.Equal("booklet.pdf", questionExam.ExamBookletUrl);
        Assert.Equal("answers.pdf", questionExam.AnswerKeyUrl);
    }

    [Fact]
    public void CloneCreatesAnIndependentCopyOfTheExam()
    {
        var original = Exam();

        var copy = original.Clone();
        copy.Position = "Changed";

        Assert.NotSame(original, copy);
        Assert.Equal("exam", copy.Id);
        Assert.Equal("Analyst", original.Position);
    }

    [Fact]
    public void PublicNoticeFilesFollowTheStorageLayout()
    {
        var notice = Notice();

        Assert.Equal("files/exams/2024/INEP/notice", notice.GetExamFolder());
        Assert.Equal("files/exams/2024/INEP/notice/exam.pdf", notice.BuildExamFilePath("exam"));
        Assert.Equal("files/exams/2024/INEP/notice/exam-answer-key.pdf", notice.BuildAnswerKeyPath("exam"));
        Assert.Equal("files/exams/2024/INEP/notice/images", notice.GetImagesFolder());
    }

    [Theory]
    [InlineData(EducationLevels.Elementary, "Fundamental")]
    [InlineData(EducationLevels.HighSchool, "Médio")]
    [InlineData(EducationLevels.Undergraduate, "Superior")]
    [InlineData(EducationLevels.Technical, "Técnico")]
    [InlineData("Unknown", "Unknown")]
    public void EducationLevelHasAPortugueseDisplayName(string level, string expected)
    {
        Assert.Equal(expected, EducationLevels.GetDisplayName(level));
    }
}

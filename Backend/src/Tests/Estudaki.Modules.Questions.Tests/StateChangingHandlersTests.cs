using Estudaki.Commons.Core.Models;
using Estudaki.Modules.Ai.Application.Commands;
using Estudaki.Modules.Ai.Application.Interfaces;
using Estudaki.Modules.Ai.Domain.Entities;
using Estudaki.Modules.Comunications.Application.Commands.CreateContactMessage;
using Estudaki.Modules.Comunications.Domain.Entities;
using Estudaki.Modules.Comunications.Domain.Repositories;
using Estudaki.Modules.Questions.Application.Commands;
using Estudaki.Modules.Questions.Application.DTOs;
using Estudaki.Modules.Questions.Domain.Common;
using Estudaki.Modules.Questions.Domain.Entities;
using Estudaki.Modules.Questions.Domain.Repositories;
using Estudaki.Modules.Questions.Domain.ValueObjects;
using Estudaki.Modules.Questions.Tests.Fakes;

namespace Estudaki.Modules.Questions.Tests;

/// <summary>Issue #9 (principle IV): unit tests for command handlers that change state.</summary>
public class StateChangingHandlersTests
{
    private static Question QuestionIn(string id, params string[] examIds) => new()
    {
        Id = id,
        Exams = examIds.Select(examId => new QuestionExam { ExamId = examId, SourceExamId = examId }).ToList()
    };

    // ---- DeleteQuestion ----

    [Fact]
    public async Task DeletingTheOnlyExamOfAQuestionRemovesTheQuestion()
    {
        var questions = new FakeQuestionRepository();
        questions.Add(QuestionIn("q1", "exam-a"));

        var result = await new DeleteQuestionCommandHandler(questions, new DeleteQuestionCommandValidator())
            .HandleAsync(new DeleteQuestionCommand("q1", "exam-a"));

        Assert.True(result.Success);
        Assert.Empty(questions.Items);
    }

    [Fact]
    public async Task DeletingOneOfSeveralExamsKeepsTheQuestionInTheOthers()
    {
        var questions = new FakeQuestionRepository();
        questions.Add(QuestionIn("q1", "exam-a", "exam-b"));

        var result = await new DeleteQuestionCommandHandler(questions, new DeleteQuestionCommandValidator())
            .HandleAsync(new DeleteQuestionCommand("q1", "exam-a"));

        Assert.True(result.Success);
        var remaining = Assert.Single(Assert.Single(questions.Items).Exams);
        Assert.Equal("exam-b", remaining.ExamId);
    }

    [Theory]
    [InlineData("missing", "exam-a")]
    [InlineData("q1", "other-exam")]
    public async Task DeletingFailsForAnUnknownQuestionOrExam(string questionId, string examId)
    {
        var questions = new FakeQuestionRepository();
        questions.Add(QuestionIn("q1", "exam-a"));

        var result = await new DeleteQuestionCommandHandler(questions, new DeleteQuestionCommandValidator())
            .HandleAsync(new DeleteQuestionCommand(questionId, examId));

        Assert.False(result.Success);
        Assert.Single(questions.Items);
    }

    // ---- AddExistingQuestionIntoExam ----

    [Fact]
    public async Task AddingAnExistingQuestionLinksItToTheExam()
    {
        var questions = new FakeQuestionRepository();
        questions.Add(QuestionIn("q1", "exam-a"));
        var notices = new FakePublicNoticeRepository();
        notices.Add(new PublicNotice { Id = "notice", Year = 2024, Exams = [new Exam { Id = "exam-b", Position = "Analyst" }] });

        var result = await new AddExistingQuestionIntoExamCommandHandler(
                new AddExistingQuestionIntoExamCommandValidator(), questions, notices)
            .HandleAsync(new AddExistingQuestionIntoExamCommand(new QuestionDto { QuestionId = "q1", PublicNoticeId = "notice" }, "exam-b"));

        Assert.True(result.Success);
        var added = Assert.Single(questions.Items[0].Exams, exam => exam.ExamId == "exam-b");
        Assert.Equal("notice", added.PublicNoticeId);
        Assert.Equal(2024, added.Year);
        Assert.Equal("Analyst", added.Position);
    }

    // ---- UpdateQuestion ----

    [Fact]
    public async Task UpdatingAQuestionChangesItsContentAndNumberInTheExam()
    {
        var questions = new FakeQuestionRepository();
        questions.Add(QuestionIn("q1", "exam-a"));
        var dto = new QuestionDto
        {
            QuestionId = "q1",
            ExamId = "exam-a",
            PublicNoticeId = "notice",
            QuestionType = QuestionType.MultipleChoice,
            MainArea = "Math",
            Statement = "<p>New</p>",
            QuestionNumber = 7
        };

        var result = await new UpdateQuestionCommandHandler(new UpdateQuestionCommandValidator(), questions)
            .HandleAsync(new UpdateQuestionCommand(dto));

        Assert.True(result.Success);
        var question = questions.Items[0];
        Assert.Equal("<p>New</p>", question.Statement);
        Assert.Equal("Math", question.MainArea);
        Assert.Equal(7, question.Exams[0].QuestionNumber);
    }

    [Fact]
    public async Task UpdatingAQuestionFailsWhenItIsNotInTheExam()
    {
        var questions = new FakeQuestionRepository();
        questions.Add(QuestionIn("q1", "exam-a"));

        var result = await new UpdateQuestionCommandHandler(new UpdateQuestionCommandValidator(), questions)
            .HandleAsync(new UpdateQuestionCommand(new QuestionDto { QuestionId = "q1", ExamId = "exam-b", PublicNoticeId = "notice" }));

        Assert.False(result.Success);
    }

    // Issue #51: the "Questão anulada" checkbox was ignored.
    [Theory]
    [InlineData(false, true, true)]
    [InlineData(true, false, false)]
    [InlineData(true, null, true)]
    public async Task UpdatingAQuestionStoresWhetherItIsNullified(bool before, bool? sent, bool expected)
    {
        var questions = new FakeQuestionRepository();
        var question = QuestionIn("q1", "exam-a", "exam-b");
        question.IsNullified = before;
        questions.Add(question);

        await new UpdateQuestionCommandHandler(new UpdateQuestionCommandValidator(), questions)
            .HandleAsync(new UpdateQuestionCommand(new QuestionDto { QuestionId = "q1", ExamId = "exam-a", IsNullified = sent }));

        Assert.Equal(expected, questions.Items[0].IsNullified);
    }

    [Theory]
    [InlineData(true, true)]
    [InlineData(false, false)]
    [InlineData(null, false)]
    public async Task CreatingAQuestionStoresWhetherItIsNullified(bool? sent, bool expected)
    {
        var questions = new FakeQuestionRepository();
        var notices = new FakePublicNoticeRepository();
        notices.Add(new PublicNotice { Id = "notice", Exams = [new Exam { Id = "exam-a" }] });

        await new CreateQuestionCommandHandler(new AddNewQuestionIntoExamCommandValidator(), questions, notices)
            .HandleAsync(new CreateQuestionCommand(new QuestionDto { PublicNoticeId = "notice", ExamId = "exam-a", IsNullified = sent }));

        Assert.Equal(expected, Assert.Single(questions.Items).IsNullified);
    }

    // ---- UpdateExam ----

    [Fact]
    public async Task UpdatingAnExamPropagatesItsDataToTheQuestions()
    {
        var notices = new FakePublicNoticeRepository();
        notices.Add(new PublicNotice { Id = "notice", Exams = [new Exam { Id = "exam-a", Position = "Old" }] });
        var questions = new FakeQuestionRepository();
        questions.Add(QuestionIn("q1", "exam-a"));
        questions.Add(QuestionIn("q2", "exam-other"));
        var updated = new Exam { Id = "exam-a", Position = "New", Phase = "2", ExamBookletUrl = "b.pdf" };

        var result = await new UpdateExamCommandHandler(new UpdateExamCommandValidator(), notices, questions)
            .HandleAsync(new UpdateExamCommand(updated));

        Assert.True(result.Success);
        Assert.Equal("New", notices.Items[0].Exams[0].Position);
        var linked = questions.Items.Single(q => q.Id == "q1").Exams[0];
        Assert.Equal("New", linked.Position);
        Assert.Equal("2", linked.Phase);
        Assert.Equal("b.pdf", linked.ExamBookletUrl);
        Assert.Null(questions.Items.Single(q => q.Id == "q2").Exams[0].Position);
    }

    // ---- Areas ----

    [Fact]
    public async Task CreatingAnAreaStoresIt()
    {
        var areas = new FakeAreaRepository();

        var result = await new CreateAreaCommandHandler(new CreateAreaCommandValidator(), areas)
            .HandleAsync(new CreateAreaCommand("Mathematics", AreaType.Area));

        Assert.True(result.Success);
        Assert.Equal("Mathematics", Assert.Single(areas.Items).Name);
    }

    [Fact]
    public async Task UpdatingAnAreaChangesNameAndType()
    {
        var areas = new FakeAreaRepository();
        areas.Items.Add(Area.Create("Math", AreaType.Area));
        var id = areas.Items[0].Id;

        var result = await new UpdateAreaCommandHandler(new UpdateAreaCommandValidator(), areas)
            .HandleAsync(new UpdateAreaCommand(id, "Algebra", AreaType.SubArea));

        Assert.True(result.Success);
        Assert.Equal("Algebra", areas.Items[0].Name);
        Assert.Equal("SubArea", areas.Items[0].Type);
    }

    [Fact]
    public async Task UpdatingAnUnknownAreaFails()
    {
        var result = await new UpdateAreaCommandHandler(new UpdateAreaCommandValidator(), new FakeAreaRepository())
            .HandleAsync(new UpdateAreaCommand("missing", "Algebra", AreaType.SubArea));

        Assert.False(result.Success);
    }

    // ---- AI prompts ----

    [Fact]
    public async Task CreatingAPromptWithAnExistingNameFails()
    {
        var prompts = new FakeAiRepository();
        prompts.Add(new AIPrompt("review-question", "content") { Id = "p1" });

        var result = await new CreateAIPromptCommandHandler(new CreateAIPromptCommandValidator(), prompts)
            .HandleAsync(new CreateAIPromptCommand("review-question", "other", null));

        Assert.False(result.Success);
        Assert.Single(prompts.Items);
    }

    [Fact]
    public async Task CreatingANewPromptStoresIt()
    {
        var prompts = new FakeAiRepository();

        var result = await new CreateAIPromptCommandHandler(new CreateAIPromptCommandValidator(), prompts)
            .HandleAsync(new CreateAIPromptCommand("review-question", "content", null));

        Assert.True(result.Success);
        Assert.Equal("review-question", Assert.Single(prompts.Items).Name);
    }

    [Fact]
    public async Task UpdatingAPromptChangesItsContent()
    {
        var prompts = new FakeAiRepository();
        prompts.Add(new AIPrompt("review-question", "old", "description") { Id = "p1" });

        var result = await new UpdateAIPromptCommandHandler(new UpdateAIPromptCommandValidator(), prompts)
            .HandleAsync(new UpdateAIPromptCommand("p1", "new", null));

        Assert.True(result.Success);
        Assert.Equal("new", prompts.Items[0].Content);
        Assert.Equal("description", prompts.Items[0].Description);
    }

    [Fact]
    public async Task DeletingAPromptRemovesIt()
    {
        var prompts = new FakeAiRepository();
        prompts.Add(new AIPrompt("review-question", "content") { Id = "p1" });

        var result = await new DeleteAIPromptCommandHandler(new DeleteAIPromptCommandValidator(), prompts)
            .HandleAsync(new DeleteAIPromptCommand("p1"));

        Assert.True(result.Success);
        Assert.Empty(prompts.Items);
    }

    [Fact]
    public async Task UpdatingOrDeletingAnUnknownPromptFails()
    {
        var prompts = new FakeAiRepository();

        var update = await new UpdateAIPromptCommandHandler(new UpdateAIPromptCommandValidator(), prompts)
            .HandleAsync(new UpdateAIPromptCommand("missing", "new", null));
        var delete = await new DeleteAIPromptCommandHandler(new DeleteAIPromptCommandValidator(), prompts)
            .HandleAsync(new DeleteAIPromptCommand("missing"));

        Assert.False(update.Success);
        Assert.False(delete.Success);
    }

    // ---- Contact messages ----

    [Fact]
    public async Task ContactMessageIsStored()
    {
        var messages = new FakeContactMessageRepository();

        var result = await new CreateContactMessageCommandHandler(messages, new CreateContactMessageCommandValidator())
            .HandleAsync(new CreateContactMessageCommand("Ana", "ana@example.com", "A message long enough.", true, null));

        Assert.True(result.Success);
        var message = Assert.Single(messages.Items);
        Assert.Equal("ana@example.com", message.Email);
        Assert.True(message.CanBeReplied);
    }

    [Fact]
    public async Task InvalidContactMessageIsNotStored()
    {
        var messages = new FakeContactMessageRepository();

        var result = await new CreateContactMessageCommandHandler(messages, new CreateContactMessageCommandValidator())
            .HandleAsync(new CreateContactMessageCommand("", "not-an-email", "short", false, null));

        Assert.False(result.Success);
        Assert.Empty(messages.Items);
    }

    // ---- IndexNow result ----

    [Theory]
    [InlineData(true, IndexNowStatus.Submitted)]
    [InlineData(false, IndexNowStatus.Failed)]
    public async Task IndexNowResultIsRecordedOnTheQuestions(bool submitted, string expected)
    {
        var questions = new FakeQuestionRepository();

        await new RegisterIndexNowResultCommandHandler(questions)
            .HandleAsync(new RegisterIndexNowResultCommand(["q1", "q2"], submitted, 202));

        var recorded = Assert.Single(questions.IndexNowResults);
        Assert.Equal(["q1", "q2"], recorded.QuestionIds);
        Assert.Equal(expected, recorded.Status);
        Assert.Equal(202, recorded.HttpStatus);
    }

    private sealed class FakeAiRepository : InMemoryRepository<AIPrompt>, IAiRepository
    {
        public Task<AIPrompt?> GetByNameAsync(string name) =>
            Task.FromResult(Items.FirstOrDefault(prompt => prompt.Name == name));
    }

    private sealed class FakeContactMessageRepository : InMemoryRepository<ContactMessage>, IContactMessageRepository;
}

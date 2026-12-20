using Estudaki.Modules.Questions.Application.Commands.Reviews.DecideQuestionReviewItem;
using Estudaki.Modules.Questions.Domain.Entities;
using Estudaki.Modules.Questions.Domain.Repositories;
using Estudaki.Modules.Questions.Domain.Reviews;
using Estudaki.Modules.Questions.Domain.ValueObjects;
using Estudaki.Modules.Questions.Tests.Fakes;
using FluentValidation;
using Microsoft.Extensions.Logging.Abstractions;
using MongoDB.Bson;

namespace Estudaki.Modules.Questions.Tests;

public class DecideQuestionReviewItemCommandHandlerTests
{
    private readonly ReviewTestContext _context = new();

    private DecideQuestionReviewItemCommandHandler Handler() => new(
        new DecideQuestionReviewItemCommandValidator(), _context.Reviews, _context.Questions, _context.Supports,
        _context.Areas, _context.Details(), _context.Progress, NullLogger<DecideQuestionReviewItemCommandHandler>.Instance);

    /// <summary>The visible changes of an item, as the panel shows them.</summary>
    private async Task<IReadOnlyList<QuestionReviewChange>> ChangesOf(QuestionReviewRequest review, string field)
    {
        var (context, _) = await _context.Details().LoadAsync(review);
        return context?.Items.FirstOrDefault(item => item.Field == field)?.Changes ?? [];
    }

    /// <summary>Gives every change of the item the same decision (test helper; the API has no such shortcut).</summary>
    private async Task<DecideQuestionReviewItemResult> Decide(QuestionReviewRequest review, string field,
        ReviewDecision decision = ReviewDecision.Accepted)
    {
        var changes = await ChangesOf(review, field);
        var decisions = changes.Count == 0
            ? [new ReviewChangeDecision("unknown", decision, null)]
            : changes.Select(change => new ReviewChangeDecision(change.Id, decision, null)).ToList();
        return await Decide(review, field, decisions);
    }

    private Task<DecideQuestionReviewItemResult> Decide(QuestionReviewRequest review, string field,
        IReadOnlyList<ReviewChangeDecision> changes)
        => Handler().HandleAsync(new DecideQuestionReviewItemCommand(review.Id, field, changes, "ana"));

    private Question Question(Action<Question>? configure = null)
        => _context.AddQuestion(_context.AddPublicNotice(), configure);

    [Fact]
    public async Task Accepting_applies_the_correction_with_the_images_back()
    {
        var question = Question(q => q.Statement = "<p>Qual e a pena? <img src=\"https://cdn/x.png\"></p>");
        var review = _context.AwaitingReview(question, corrected =>
        {
            corrected.Statement.Text = "<p>Qual é a pena? [imagem]</p>";
            corrected.Alternatives[1].Text = "Segunda";
        });

        var result = await Decide(review, "statement");

        Assert.Null(result.Error);
        Assert.Equal("<p>Qual é a pena? <img src=\"https://cdn/x.png\"></p>", question.Statement);
        Assert.Equal(QuestionReviewItemState.Accepted, result.Detail!.Items.Single(item => item.Field == "statement").State);
        Assert.Equal(QuestionReviewStatus.AwaitingDecision, review.Status);
        Assert.Empty(_context.Notifier.Updates);
        Assert.True(question.Choices![0].IsCorrect);
        Assert.Equal("A", question.Choices[0].Option);
    }

    [Fact]
    public async Task Rejecting_does_not_change_the_question()
    {
        var question = Question();
        var review = _context.AwaitingReview(question, corrected => corrected.Alternatives[0].Text = "Primeira");

        var result = await Decide(review, "alternative:A", ReviewDecision.Rejected);

        Assert.Null(result.Error);
        Assert.Equal("First", question.Choices![0].Explanation);
        Assert.Equal(QuestionReviewItemState.Rejected, result.Detail!.Items.Single().State);
    }

    [Fact]
    public async Task Accepting_an_alternative_changes_only_its_explanation()
    {
        var question = Question();
        var review = _context.AwaitingReview(question, corrected => corrected.Alternatives[1].Text = "Segunda");

        await Decide(review, "alternative:B");

        Assert.Equal("Segunda", question.Choices![1].Explanation);
        Assert.Equal("First", question.Choices[0].Explanation);
        Assert.False(question.Choices[1].IsCorrect);
    }

    [Fact]
    public async Task An_outdated_item_cannot_be_accepted_but_can_be_rejected()
    {
        var question = Question();
        var review = _context.AwaitingReview(question, corrected =>
        {
            corrected.Statement.Text = "<p>Enunciado</p>";
            corrected.Alternatives[0].Text = "Primeira";
        });
        question.Statement = "<p>Editado à mão</p>";

        Assert.Equal(DecideQuestionReviewItemError.ItemOutdated, (await Decide(review, "statement")).Error);
        Assert.Equal("<p>Editado à mão</p>", question.Statement);

        Assert.Null((await Decide(review, "statement", ReviewDecision.Rejected)).Error);
    }

    [Fact]
    public async Task A_change_between_the_check_and_the_write_is_outdated()
    {
        var question = Question();
        var review = _context.AwaitingReview(question, corrected =>
        {
            corrected.Statement.Text = "<p>Enunciado</p>";
            corrected.Alternatives[0].Text = "Primeira";
        });
        _context.Questions.FailConditionalWrites = true;

        Assert.Equal(DecideQuestionReviewItemError.ItemOutdated, (await Decide(review, "statement")).Error);
        Assert.False(review.IsDecided("statement"));
    }

    [Fact]
    public async Task Already_decided_and_concurrent_decisions_are_reported()
    {
        var question = Question();
        var review = _context.AwaitingReview(question, corrected =>
        {
            corrected.Statement.Text = "<p>Enunciado</p>";
            corrected.Alternatives[0].Text = "Primeira";
        });
        await Decide(review, "statement", ReviewDecision.Rejected);

        Assert.Equal(DecideQuestionReviewItemError.ItemAlreadyDecided, (await Decide(review, "statement")).Error);

        _context.Reviews.DecisionResults.Enqueue(DecisionSaveResult.AlreadyDecided);
        Assert.Equal(DecideQuestionReviewItemError.ItemAlreadyDecided,
            (await Decide(review, "alternative:A", ReviewDecision.Rejected)).Error);
    }

    [Fact]
    public async Task Unknown_item_review_and_closed_review_are_rejected()
    {
        var question = Question();
        var review = _context.AwaitingReview(question, corrected => corrected.Statement.Text = "<p>x</p>");

        Assert.Equal(DecideQuestionReviewItemError.ItemNotFound, (await Decide(review, "alternative:Z")).Error);
        Assert.Equal(DecideQuestionReviewItemError.ReviewNotFound,
            (await Handler().HandleAsync(new DecideQuestionReviewItemCommand(Guid.NewGuid(), "statement",
                [new ReviewChangeDecision("x", ReviewDecision.Accepted, null)], "ana"))).Error);

        var pending = _context.AddReview(Question());
        Assert.Equal(DecideQuestionReviewItemError.NotAwaitingDecision, (await Decide(pending, "statement")).Error);

        await Assert.ThrowsAsync<ValidationException>(() =>
            Handler().HandleAsync(new DecideQuestionReviewItemCommand(review.Id, "", [new ReviewChangeDecision("x", (ReviewDecision)9, null)], "ana")));
    }

    [Fact]
    public async Task Accepting_a_support_changes_the_shared_text()
    {
        var notice = _context.AddPublicNotice();
        var support = new QuestionSupport { Id = ObjectId.GenerateNewId().ToString(), PublicNoticeId = notice.Id, Content = "<p>Texto base</p>" };
        _context.Supports.Add(support);
        var question = _context.AddQuestion(notice, q => q.QuestionSupports = [support.Id]);
        var other = _context.AddQuestion(notice, q => q.QuestionSupports = [support.Id]);
        var review = _context.AwaitingReview(question, corrected => corrected.QuestionSupports[0].Text = "<p>Texto base.</p>");

        var result = await Decide(review, $"support:{support.Id}");

        Assert.Null(result.Error);
        Assert.Equal("<p>Texto base.</p>", support.Content);
        Assert.Equal(2, result.Detail!.Items.Single().SupportUsageCount);
        Assert.Contains(support.Id, other.QuestionSupports!);
    }

    [Fact]
    public async Task Accepting_a_classification_registers_the_missing_areas()
    {
        _context.Areas.Add(Area.Create("Penas", AreaType.SubArea));
        var question = Question();
        var review = _context.AwaitingReview(question, corrected =>
        {
            corrected.MainArea = "Direito Novo";
            corrected.SubAreas = ["Penas", "Inventada"];
        });

        Assert.Null((await Decide(review, "mainArea")).Error);
        Assert.Null((await Decide(review, "subAreas")).Error);

        Assert.Equal("Direito Novo", question.MainArea);
        Assert.Equal(["Inventada", "Penas"], question.SubAreas!.Order());
        Assert.Single(_context.Areas.Items, area => area.Name == "Direito Novo" && area.Type == nameof(AreaType.Area));
        Assert.Single(_context.Areas.Items, area => area.Name == "Inventada" && area.Type == nameof(AreaType.SubArea));
        Assert.Single(_context.Areas.Items, area => area.Name == "Penas");
    }

    [Fact]
    public async Task A_classification_longer_than_the_registry_allows_is_invalid()
    {
        var question = Question();
        var review = _context.AwaitingReview(question, corrected =>
        {
            corrected.MainArea = new string('x', 121);
            corrected.SubAreas = ["Penas", new string('y', 121)];
        });

        Assert.Equal(DecideQuestionReviewItemError.InvalidClassification, (await Decide(review, "mainArea")).Error);
        Assert.Equal(DecideQuestionReviewItemError.InvalidClassification, (await Decide(review, "subAreas")).Error);
        Assert.Equal("Direito Penal", question.MainArea);
        Assert.False(review.IsDecided("mainArea"));
        Assert.Empty(_context.Areas.Items);
    }

    private const string BeforeE = "por meio da união de esforços com os o países da UniãoEuropéia.";
    private const string AfterE = "por meio da união de esforços com os países da União Européia.";

    private QuestionReviewRequest ReviewOfAlternativeE(out Question question)
    {
        var current = Question(q => q.Choices![1].Explanation = BeforeE);
        question = current;
        return _context.AwaitingReview(current, corrected => corrected.Alternatives[1].Text = AfterE);
    }

    [Fact]
    public async Task Partial_acceptance_applies_only_the_accepted_changes_and_keeps_the_note()
    {
        var review = ReviewOfAlternativeE(out var question);
        var changes = await ChangesOf(review, "alternative:B");
        Assert.Equal(2, changes.Count);

        var result = await Decide(review, "alternative:B",
        [
            new ReviewChangeDecision(changes[0].Id, ReviewDecision.Rejected, "  Está assim no caderno oficial. "),
            new ReviewChangeDecision(changes[1].Id, ReviewDecision.Accepted, null)
        ]);

        Assert.Null(result.Error);
        Assert.Equal("por meio da união de esforços com os o países da União Européia.", question.Choices![1].Explanation);
        var item = result.Detail!.Items.Single(candidate => candidate.Field == "alternative:B");
        Assert.Equal(QuestionReviewItemState.PartiallyAccepted, item.State);
        Assert.Equal([ReviewDecision.Rejected, ReviewDecision.Accepted], item.Changes.Select(change => change.Decision!.Value));

        var decision = review.Decisions.Single();
        Assert.Equal(ReviewDecision.PartiallyAccepted, decision.Decision);
        Assert.Equal(2, decision.Changes.Count);

        var note = Assert.Single(_context.Reviews.Notes);
        Assert.Equal("Está assim no caderno oficial.", note.Note);
        Assert.Equal(ReviewNoteTarget.Question, note.TargetType);
        Assert.Equal(question.Id, note.TargetId);
        Assert.Equal("alternative:B", note.Field);
        Assert.Equal(changes[0].Removed, note.Removed);
        Assert.Equal(changes[0].ContextBefore, note.ContextBefore);
        Assert.Equal(review.Id, note.ConsultationId);
        Assert.Equal("ana", note.CreatedBy);
    }

    [Fact]
    public async Task Rejecting_every_change_keeps_the_question_and_rejects_the_item()
    {
        var review = ReviewOfAlternativeE(out var question);

        var result = await Decide(review, "alternative:B", ReviewDecision.Rejected);

        Assert.Null(result.Error);
        Assert.Equal(BeforeE, question.Choices![1].Explanation);
        Assert.Equal(QuestionReviewItemState.Rejected, result.Detail!.Items.Single().State);
        Assert.Empty(_context.Reviews.Notes);
    }

    [Fact]
    public async Task Every_visible_change_must_be_decided_exactly_once()
    {
        var review = ReviewOfAlternativeE(out var question);
        var changes = await ChangesOf(review, "alternative:B");
        var accept = (string id) => new ReviewChangeDecision(id, ReviewDecision.Accepted, null);

        Assert.Equal(DecideQuestionReviewItemError.ChangesMismatch,
            (await Decide(review, "alternative:B", [accept(changes[0].Id)])).Error);
        Assert.Equal(DecideQuestionReviewItemError.ChangesMismatch,
            (await Decide(review, "alternative:B", [accept(changes[0].Id), accept("unknown")])).Error);
        Assert.Equal(DecideQuestionReviewItemError.ChangesMismatch,
            (await Decide(review, "alternative:B", [accept(changes[0].Id), accept(changes[0].Id), accept(changes[1].Id)])).Error);

        Assert.Equal(BeforeE, question.Choices![1].Explanation);
        Assert.False(review.IsDecided("alternative:B"));
    }

    [Theory]
    [InlineData(ReviewDecision.Rejected, "   ")]
    [InlineData(ReviewDecision.Accepted, "nota em mudança aceita")]
    [InlineData(ReviewDecision.PartiallyAccepted, null)]
    public async Task Invalid_change_decisions_or_notes_are_rejected(ReviewDecision decision, string? note)
    {
        var review = ReviewOfAlternativeE(out _);
        var changes = await ChangesOf(review, "alternative:B");

        await Assert.ThrowsAsync<ValidationException>(() => Decide(review, "alternative:B",
            changes.Select(change => new ReviewChangeDecision(change.Id, decision, note)).ToList()));
    }

    [Fact]
    public async Task A_note_longer_than_500_characters_is_rejected()
    {
        var review = ReviewOfAlternativeE(out _);
        var changes = await ChangesOf(review, "alternative:B");

        await Assert.ThrowsAsync<ValidationException>(() => Decide(review, "alternative:B",
            changes.Select(change => new ReviewChangeDecision(change.Id, ReviewDecision.Rejected, new string('x', 501))).ToList()));
    }

    [Fact]
    public async Task A_note_on_a_support_text_belongs_to_the_support()
    {
        var notice = _context.AddPublicNotice();
        var support = new QuestionSupport { Id = ObjectId.GenerateNewId().ToString(), PublicNoticeId = notice.Id, Content = "<p>Texto base</p>" };
        _context.Supports.Add(support);
        var question = _context.AddQuestion(notice, q => q.QuestionSupports = [support.Id]);
        var review = _context.AwaitingReview(question, corrected => corrected.QuestionSupports[0].Text = "<p>Texto base.</p>");
        var change = Assert.Single(await ChangesOf(review, $"support:{support.Id}"));

        await Decide(review, $"support:{support.Id}", [new ReviewChangeDecision(change.Id, ReviewDecision.Rejected, "Original.")]);

        var note = Assert.Single(_context.Reviews.Notes);
        Assert.Equal(ReviewNoteTarget.QuestionSupport, note.TargetType);
        Assert.Equal(support.Id, note.TargetId);
        Assert.Equal("<p>Texto base</p>", support.Content);
    }

    [Fact]
    public async Task Partial_acceptance_puts_the_images_back()
    {
        var question = Question(q => q.Statement = "<p>Qual e a pena? <img src=\"https://cdn/x.png\"> do reu</p>");
        var review = _context.AwaitingReview(question, corrected => corrected.Statement.Text = "<p>Qual é a pena? [imagem] do réu</p>");
        var changes = await ChangesOf(review, "statement");
        Assert.Equal(2, changes.Count);

        await Decide(review, "statement",
        [
            new ReviewChangeDecision(changes[0].Id, ReviewDecision.Accepted, null),
            new ReviewChangeDecision(changes[1].Id, ReviewDecision.Rejected, null)
        ]);

        Assert.Equal("<p>Qual é a pena? <img src=\"https://cdn/x.png\"> do reu</p>", question.Statement);
    }

    [Fact]
    public async Task Deciding_the_last_item_closes_the_review_and_notifies()
    {
        var question = Question();
        var review = _context.AwaitingReview(question, corrected =>
        {
            corrected.Statement.Text = "<p>Enunciado</p>";
            corrected.Alternatives[0].Text = "Primeira";
        });

        await Decide(review, "statement");
        var result = await Decide(review, "alternative:A", ReviewDecision.Rejected);

        Assert.Equal(QuestionReviewStatus.Decided, review.Status);
        Assert.Equal("Decided", result.Detail!.Status);
        var update = Assert.Single(_context.Notifier.Updates);
        Assert.Equal("Decided", update.Status);
        Assert.Equal(1, update.Counts.Decided);
    }
}

using Estudaki.Modules.Questions.Application.Queries.Reviews.GetQuestionReviewNotes;
using Estudaki.Modules.Questions.Domain.Entities;
using Estudaki.Modules.Questions.Tests.Fakes;
using MongoDB.Bson;

namespace Estudaki.Modules.Questions.Tests;

public class GetQuestionReviewNotesQueryHandlerTests
{
    private readonly ReviewTestContext _context = new();

    private GetQuestionReviewNotesQueryHandler Handler() => new(_context.Questions, _context.Notes);

    [Fact]
    public async Task Lists_the_notes_of_the_question_and_of_its_support_texts()
    {
        var notice = _context.AddPublicNotice();
        var support = new QuestionSupport { Id = ObjectId.GenerateNewId().ToString(), PublicNoticeId = notice.Id, Content = "<p>Base</p>" };
        _context.Supports.Add(support);
        var question = _context.AddQuestion(notice, q => q.QuestionSupports = [support.Id]);
        _context.AddNote(ReviewNoteTarget.Question, question.Id, "alternative:B", "Da questão.");
        _context.AddNote(ReviewNoteTarget.QuestionSupport, support.Id, $"support:{support.Id}", "Do texto de apoio.");
        _context.AddNote(ReviewNoteTarget.Question, ObjectId.GenerateNewId().ToString(), "statement", "De outra.");

        var notes = await Handler().HandleAsync(new GetQuestionReviewNotesQuery(question.Id));

        Assert.NotNull(notes);
        Assert.Equal(["Da questão.", "Do texto de apoio."], notes!.Select(note => note.Note).Order());
    }

    [Fact]
    public async Task A_missing_question_has_no_notes()
        => Assert.Null(await Handler().HandleAsync(new GetQuestionReviewNotesQuery(ObjectId.GenerateNewId().ToString())));
}

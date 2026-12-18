using Estudaki.Modules.Questions.Application.Commands;
using Estudaki.Modules.Questions.Domain.Entities;
using Estudaki.Modules.Questions.Domain.Extensions;
using Estudaki.Modules.Questions.Tests.Fakes;

namespace Estudaki.Modules.Questions.Tests;

/// <summary>
/// Unifying public notices moves each exam file to the target notice's folder. Each file
/// (booklet, answer key) is moved only when its own path changes.
/// </summary>
public class UnifyPublicNoticeStorageTests
{
    private readonly FakePublicNoticeRepository _notices = new();
    private readonly InMemoryFileStorage _storage = new();

    private readonly PublicNotice _target = new() { Id = "target", Year = 2024, ExaminerOrganization = "org" };
    private readonly PublicNotice _source = new() { Id = "source", Year = 2023, ExaminerOrganization = "org" };

    private UnifyPublicNoticeCommandHandler CreateHandler() => new(
        new UnifyPublicNoticeCommandValidator(), new FakeQuestionSupportRepository(), new FakeQuestionRepository(), _notices, _storage);

    private Exam StoredExam(PublicNotice owner, string bookletKey, string answerKeyKey)
    {
        _storage.Keys.Add(bookletKey);
        _storage.Keys.Add(answerKeyKey);
        var exam = new Exam
        {
            Id = "exam1",
            ExamBookletUrl = _storage.GetPublicUrl(bookletKey),
            AnswerKeyUrl = _storage.GetPublicUrl(answerKeyKey)
        };
        owner.Exams.Add(exam);
        return exam;
    }

    private Task<Estudaki.Commons.Core.CQRS.CommandResult> Unify()
    {
        _notices.Add(_target);
        _notices.Add(_source);
        return CreateHandler().HandleAsync(new UnifyPublicNoticeCommand([_target.Id, _source.Id]));
    }

    [Fact]
    public async Task MovesTheBookletWhenOnlyTheBookletPathChanges()
    {
        var exam = StoredExam(_source,
            bookletKey: _source.BuildExamFilePath("exam1"),
            answerKeyKey: _target.BuildAnswerKeyPath("exam1"));

        var result = await Unify();

        Assert.True(result.Success);
        Assert.Contains(_target.BuildExamFilePath("exam1"), _storage.Keys);
        Assert.Equal(_storage.GetPublicUrl(_target.BuildExamFilePath("exam1")), exam.ExamBookletUrl);
    }

    [Fact]
    public async Task KeepsTheBookletWhenItIsAlreadyInPlaceAndOnlyTheAnswerKeyMoves()
    {
        var exam = StoredExam(_target,
            bookletKey: _target.BuildExamFilePath("exam1"),
            answerKeyKey: _source.BuildAnswerKeyPath("exam1"));

        var result = await Unify();

        Assert.True(result.Success);
        Assert.Contains(_target.BuildExamFilePath("exam1"), _storage.Keys);
        Assert.DoesNotContain(_storage.Moves, move => move.Source == _target.BuildExamFilePath("exam1"));
        Assert.Equal(_storage.GetPublicUrl(_target.BuildAnswerKeyPath("exam1")), exam.AnswerKeyUrl);
    }
}

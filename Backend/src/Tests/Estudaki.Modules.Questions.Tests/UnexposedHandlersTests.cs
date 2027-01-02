using Estudaki.Modules.Questions.Application.Commands;
using Estudaki.Modules.Questions.Application.DTOs;
using Estudaki.Modules.Questions.Domain.Entities;
using Estudaki.Modules.Questions.Domain.Extensions;
using Estudaki.Modules.Questions.Domain.ValueObjects;
using Estudaki.Modules.Questions.Tests.Fakes;

namespace Estudaki.Modules.Questions.Tests;

/// <summary>Issue #3: handlers without an endpoint also fail with the codes of the contract.</summary>
public class UnexposedHandlersTests
{
    private readonly FakePublicNoticeRepository _notices = new();
    private readonly FakeQuestionRepository _questions = new();
    private readonly FakeQuestionSupportRepository _supports = new();
    private readonly InMemoryFileStorage _storage = new();

    private Task<Estudaki.Commons.Core.CQRS.CommandResult> UpdateNotice(string id)
        => new UpdatePublicNoticeCommandHandler(new UpdatePublicNoticeCommandValidator(), _notices, _questions)
            .HandleAsync(new UpdatePublicNoticeCommand(new PublicNoticeDto { Id = id, Year = 2026, ExaminerOrganization = "New" }));

    private Task<Estudaki.Commons.Core.CQRS.CommandResult> DeleteSupport(string id)
        => new DeleteQuestionSupportCommandHandler(new DeleteQuestionSupportCommandValidator(), _supports)
            .HandleAsync(new DeleteQuestionSupportCommand(id));

    private Task<Estudaki.Commons.Core.CQRS.CommandResult> Unify(params string[] ids)
        => new UnifyPublicNoticeCommandHandler(new UnifyPublicNoticeCommandValidator(), _supports, _questions, _notices, _storage)
            .HandleAsync(new UnifyPublicNoticeCommand([.. ids]));

    [Fact]
    public async Task Updating_a_notice_propagates_its_data_to_the_questions()
    {
        _notices.Add(new PublicNotice { Id = "notice", Year = 2024 });
        _questions.Add(new Question { Id = "q1", Exams = [new QuestionExam { ExamId = "exam", PublicNoticeId = "notice" }] });

        Assert.True((await UpdateNotice("notice")).Success);

        Assert.Equal(2026, Assert.Single(_notices.Items).Year);
        var exam = Assert.Single(Assert.Single(_questions.Items).Exams);
        Assert.Equal((2026, "New"), (exam.Year, exam.ExaminerOrganization));
    }

    [Fact]
    public async Task Updating_a_missing_notice_fails()
        => Assert.Equal("public_notice.not_found", (await UpdateNotice("missing")).Error?.Code);

    [Fact]
    public async Task Deleting_a_support_removes_it()
    {
        _supports.Add(new QuestionSupport { Id = "s1" });

        Assert.True((await DeleteSupport("s1")).Success);
        Assert.Empty(_supports.Items);
    }

    [Fact]
    public async Task Deleting_a_missing_support_fails()
        => Assert.Equal("question_support.not_found", (await DeleteSupport("missing")).Error?.Code);

    [Fact]
    public async Task Unifying_a_missing_notice_fails()
        => Assert.Equal("public_notice.not_found", (await Unify("missing")).Error?.Code);

    [Fact]
    public async Task Unifying_stops_when_the_storage_fails()
    {
        var source = new PublicNotice { Id = "source", Year = 2023, ExaminerOrganization = "org" };
        source.Exams.Add(new Exam { Id = "exam", ExamBookletUrl = _storage.GetPublicUrl(source.BuildExamFilePath("exam")) });
        _notices.Add(new PublicNotice { Id = "target", Year = 2024, ExaminerOrganization = "org" });
        _notices.Add(source);
        _storage.Fails = true;

        Assert.Equal("public_notice.unification_failed", (await Unify("target", "source")).Error?.Code);
        Assert.Equal(2, _notices.Items.Count);
    }
}

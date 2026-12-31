using System.Diagnostics;
using Estudaki.Commons.Core.CQRS;
using Estudaki.Modules.Questions.Domain.Duplicates;
using Estudaki.Modules.Questions.Domain.Entities;
using Estudaki.Modules.Questions.Domain.Repositories;
using FluentValidation;
using Microsoft.Extensions.Logging;

namespace Estudaki.Modules.Questions.Application.Queries.GetDuplicateQuestionGroups;

public sealed class GetDuplicateQuestionGroupsQueryHandler(
    IValidator<GetDuplicateQuestionGroupsQuery> validator,
    IQuestionRepository questions,
    IPublicNoticeRepository publicNotices,
    ILogger<GetDuplicateQuestionGroupsQueryHandler> logger)
    : IQueryHandler<GetDuplicateQuestionGroupsQuery, DuplicateQuestionGroupsResult?>
{
    private const int ExcerptLength = 160;

    public async Task<DuplicateQuestionGroupsResult?> HandleAsync(GetDuplicateQuestionGroupsQuery query,
        CancellationToken cancellationToken = default)
    {
        await validator.ValidateAndThrowAsync(query, cancellationToken);

        var publicNotice = await publicNotices.GetById(query.PublicNoticeId);
        if (publicNotice is null)
            return null;

        var started = Stopwatch.GetTimestamp();
        var noticeQuestions = await questions.GetByPublicNoticeId(publicNotice.Id);
        var examOrder = publicNotice.Exams.Select((exam, index) => (exam.Id, index)).ToDictionary(item => item.Id, item => item.index);
        var groups = DuplicateQuestionGrouper.Group(noticeQuestions, publicNotice.Id, query.MinimumSimilarity)
            .Select(group => ToDto(group, publicNotice.Id, examOrder))
            .ToList();

        logger.LogInformation(
            "Duplicate question analysis of public notice {PublicNoticeId} at {MinimumSimilarity}%: {QuestionCount} questions, {GroupCount} groups in {ElapsedMs} ms",
            publicNotice.Id, query.MinimumSimilarity, noticeQuestions.Count, groups.Count,
            (long)Stopwatch.GetElapsedTime(started).TotalMilliseconds);

        return new DuplicateQuestionGroupsResult(query.MinimumSimilarity, noticeQuestions.Count, groups);
    }

    private static DuplicateQuestionGroupDto ToDto(DuplicateQuestionGroup group, string publicNoticeId, Dictionary<string, int> examOrder)
    {
        var ordered = group.Questions
            .Select(question => (Question: question, Exams: question.Exams
                .Where(exam => exam.PublicNoticeId == publicNoticeId)
                .OrderBy(exam => examOrder.GetValueOrDefault(exam.ExamId, int.MaxValue))
                .ThenBy(exam => exam.QuestionNumber)
                .Select(exam => new DuplicateQuestionExam(exam.ExamId, exam.QuestionNumber))
                .Distinct()
                .ToList()))
            .OrderBy(item => examOrder.GetValueOrDefault(item.Exams[0].ExamId, int.MaxValue))
            .ThenBy(item => item.Exams[0].QuestionNumber)
            .ToList();
        var versions = ordered.Select(item => item.Question).ToList();

        return new DuplicateQuestionGroupDto(
            group.Similarity,
            Excerpt(versions[0].Statement),
            versions.Skip(1).Any(other => AlternativeMatcher.OrderDiffers(AlternativeMatcher.Match(Texts(versions[0]), Texts(other)))),
            MeaningInversionDetector.Detect(versions),
            ordered.Select(item => new DuplicateQuestionDto(
                item.Question.Id, item.Question.IsPublished, QuestionContentHash.Of(item.Question), item.Exams)).ToList());
    }

    private static string Excerpt(string? statement)
    {
        var text = QuestionTextNormalizer.PlainText(statement);
        if (text.Length <= ExcerptLength)
            return text;
        var end = text.LastIndexOf(' ', ExcerptLength);
        return $"{text[..(end > 0 ? end : ExcerptLength)]}…";
    }

    private static List<string?> Texts(Question question)
        => (question.Choices ?? []).Select(choice => choice.Explanation).ToList();
}

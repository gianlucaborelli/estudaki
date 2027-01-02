using Estudaki.Commons.Core.CQRS;
using Estudaki.Commons.Storage.Files;
using Estudaki.Modules.Questions.Application.Errors;
using Estudaki.Modules.Questions.Domain.Entities;
using Estudaki.Modules.Questions.Domain.Extensions;
using Estudaki.Modules.Questions.Domain.Repositories;
using Estudaki.Modules.Questions.Domain.ValueObjects;
using FluentValidation;
using FluentValidation.Results;

namespace Estudaki.Modules.Questions.Application.Commands;

public class UnifyPublicNoticeCommandHandler : CommandHandler, ICommandHandler<UnifyPublicNoticeCommand, CommandResult>
{
    private readonly IValidator<UnifyPublicNoticeCommand> _validator;
    private readonly IQuestionSupportRepository _questionSupportRepository;
    private readonly IQuestionRepository _questionRepository;
    private readonly IPublicNoticeRepository _publicNoticeRepository;
    private readonly IFileStorage _fileStorage;

    public UnifyPublicNoticeCommandHandler(
        IValidator<UnifyPublicNoticeCommand> validator, 
        IQuestionSupportRepository questionSupportRepository,
        IQuestionRepository questionRepository,
        IPublicNoticeRepository publicNoticeRepository,
        IFileStorage fileStorage)
    {
        _validator = validator;
        _questionSupportRepository = questionSupportRepository;
        _questionRepository = questionRepository;
        _publicNoticeRepository = publicNoticeRepository;
        _fileStorage = fileStorage;
    }

    private PublicNotice publicNoticeToUnify = new();

    public async Task<CommandResult> HandleAsync(UnifyPublicNoticeCommand command, CancellationToken cancellationToken = default)
    {
        SetValidationResult(await _validator.ValidateAsync(command, cancellationToken));
        if (!CommandResult.Success) return Result();
        
        var publicNotices = new List<PublicNotice>();
        var questionSupports = new List<QuestionSupport>();
        var questions = new List<Question>();

        foreach (var publicNoticeId in command.PublicNoticeIds)
        {
            var publicNotice = await _publicNoticeRepository.GetById(publicNoticeId);
            if (publicNotice is null)
            {
                AddError(QuestionErrors.PublicNoticeNotFound);
                return Result();
            }
            publicNotices.Add(publicNotice);

            var supports = await _questionSupportRepository.GetAllByPublicNoticeIdAsync(publicNoticeId);
            questionSupports.AddRange(supports);

            var examQuestions = await _questionRepository.GetByPublicNoticeId(publicNoticeId);
            questions.AddRange(examQuestions);
        }

        publicNoticeToUnify = publicNotices.First();

        publicNoticeToUnify.Exams = publicNotices.SelectMany(pn => pn.Exams).ToList();

        foreach(var exam in publicNoticeToUnify.Exams)
        {
            var oldExamBookletUrl = ExtractPathKey(exam.ExamBookletUrl);
            var oldExamAnswerKeyUrl = ExtractPathKey(exam.AnswerKeyUrl);

            var newExamBookletUrl = publicNoticeToUnify.BuildExamFilePath(exam.Id);
            var newExamAnswerKeyUrl = publicNoticeToUnify.BuildAnswerKeyPath(exam.Id);

            if (!string.IsNullOrEmpty(oldExamBookletUrl))
            {
                var examBookletExists = await _fileStorage.ExistsAsync(oldExamBookletUrl, cancellationToken);
                if (!examBookletExists.Success)
                {
                    AddError(QuestionErrors.PublicNoticeUnificationFailed);
                    return Result();
                }
                if (examBookletExists.Data && oldExamBookletUrl != newExamBookletUrl)
                {
                    var moved = await _fileStorage.MoveAsync(oldExamBookletUrl, newExamBookletUrl, cancellationToken);
                    if (!moved.Success)
                    {
                        AddError(QuestionErrors.PublicNoticeUnificationFailed);
                        return Result();
                    }
                    exam.ExamBookletUrl = _fileStorage.GetPublicUrl(moved.Data!);
                }
            }
            
            if(!string.IsNullOrEmpty(oldExamAnswerKeyUrl))
            {
                var examAnswerKeyExists = await _fileStorage.ExistsAsync(oldExamAnswerKeyUrl, cancellationToken);
                if (!examAnswerKeyExists.Success)
                {
                    AddError(QuestionErrors.PublicNoticeUnificationFailed);
                    return Result();
                }
                if (examAnswerKeyExists.Data && oldExamAnswerKeyUrl != newExamAnswerKeyUrl)
                {
                    var moved = await _fileStorage.MoveAsync(oldExamAnswerKeyUrl, newExamAnswerKeyUrl, cancellationToken);
                    if (!moved.Success)
                    {
                        AddError(QuestionErrors.PublicNoticeUnificationFailed);
                        return Result();
                    }
                    exam.AnswerKeyUrl = _fileStorage.GetPublicUrl(moved.Data!);
                }
            }            
        }

        foreach (var support in questionSupports)
        {
            support.PublicNoticeId = publicNoticeToUnify.Id;
        }            

        foreach (var question in questions)
        {
            var questionExam = question.Exams;

            foreach (var exam in questionExam!)
            {
                exam.PublicNoticeId = publicNoticeToUnify.Id;
                exam.Year = publicNoticeToUnify.Year;
                exam.ExamCategory = publicNoticeToUnify.ExamCategory;
                exam.ExaminerOrganization = publicNoticeToUnify.ExaminerOrganization;
                exam.ContractingOrganization = publicNoticeToUnify.ContractingOrganization;
            }
        }

        await _publicNoticeRepository.Update(publicNoticeToUnify);
        foreach (var question in questions) await _questionRepository.Update(question);
        foreach (var support in questionSupports) await _questionSupportRepository.Update(support);

        var noticesToRemove = publicNotices
            .Where(x => x.Id != publicNoticeToUnify.Id);

        foreach (var publicNoticeToRemove in noticesToRemove)
        {
            await _publicNoticeRepository.Remove(publicNoticeToRemove.Id);
        }

        return Result();
    }

    public static string ExtractPathKey(string url)
    {
        if (string.IsNullOrEmpty(url)) return "";
        return new Uri(url).AbsolutePath.TrimStart('/');
    }    
}

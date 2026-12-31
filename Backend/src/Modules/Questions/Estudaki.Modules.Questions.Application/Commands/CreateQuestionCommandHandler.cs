using Estudaki.Commons.Core.CQRS;
using Estudaki.Modules.Questions.Domain.Entities;
using Estudaki.Modules.Questions.Domain.Repositories;
using Estudaki.Modules.Questions.Domain.ValueObjects;
using FluentValidation;

namespace Estudaki.Modules.Questions.Application.Commands;

public class CreateQuestionCommandHandler : CommandHandler, ICommandHandler<CreateQuestionCommand, CommandResult>
{
    private readonly IValidator<CreateQuestionCommand> _validator;
    private readonly IQuestionRepository _questionRepository;
    private readonly IPublicNoticeRepository _publicNoticeRepository;

    public CreateQuestionCommandHandler(
        IValidator<CreateQuestionCommand> validator, 
        IQuestionRepository questionRepository, 
        IPublicNoticeRepository publicNoticeRepository)
    {
        _validator = validator;
        _questionRepository = questionRepository;
        _publicNoticeRepository = publicNoticeRepository;
    }
    public async Task<CommandResult> HandleAsync(CreateQuestionCommand command, CancellationToken cancellationToken = default)
    {
        SetValidationResult(await _validator.ValidateAsync(command, cancellationToken));
        if (!CommandResult.Success) return Result();

        var publicNotice = await _publicNoticeRepository.GetById(command.Question.PublicNoticeId);
        if (publicNotice == null)
        {
            AddError("Public notice not found.", QuestionErrorCodes.PublicNoticeNotFound);
            return Result();
        }

        var exam = publicNotice.Exams.FirstOrDefault(e => e.Id == command.Question.ExamId);
        if (exam == null)
        {
            AddError("Exam not found for the question.", QuestionErrorCodes.ExamNotFound);
            return Result();
        }

        var question = new Question();                

        question.Type = command.Question.QuestionType;
        question.MainArea = command.Question.MainArea;
        question.SubAreas = command.Question.SubAreas;
        question.QuestionSupports = command.Question.QuestionSupports.Select(s => s.Id).ToList();
        question.Statement = command.Question.Statement;
        question.Choices = command.Question.Choices;
        question.IsNullified = command.Question.IsNullified ?? false;
        question.ApplyReview(command.Reviewed);

        var examQuestion = QuestionExam.Create(exam, publicNotice);
        examQuestion.QuestionNumber = command.Question.QuestionNumber;
        question.Exams.Add(examQuestion);

        _questionRepository.Add(question);

        return Result();
    }
}

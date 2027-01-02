using Estudaki.Commons.Core.CQRS;
using Estudaki.Commons.Storage;
using Estudaki.Commons.Storage.Files;
using Estudaki.Modules.Questions.Application.Errors;
using Estudaki.Modules.Questions.Domain.Repositories;
using Estudaki.Modules.Questions.Domain.Extensions;
using FluentValidation;
using FluentValidation.Results;

namespace Estudaki.Modules.Questions.Application.Commands
{
    public class UploadExamFilesCommandHandler : CommandHandler, ICommandHandler<UploadExamFilesCommand, CommandResult>
    {
        private readonly IValidator<UploadExamFilesCommand> _validator;
        private readonly IPublicNoticeRepository _publicNoticeRepository;
        private readonly IQuestionRepository _questionRepository;
        private readonly IFileStorage _fileStorage;

        public UploadExamFilesCommandHandler(IValidator<UploadExamFilesCommand> validator, 
            IPublicNoticeRepository publicNoticeRepository, 
            IQuestionRepository questionRepository,
            IFileStorage fileStorage) : base() 
        {
            _validator = validator;
            _publicNoticeRepository = publicNoticeRepository;
            _questionRepository = questionRepository;
            _fileStorage = fileStorage;
        }

        public async Task<CommandResult> HandleAsync(UploadExamFilesCommand command, CancellationToken cancellationToken = default)
        {
            SetValidationResult(await _validator.ValidateAsync(command, cancellationToken));
            if (!CommandResult.Success) return Result();

            var publicNotice = await _publicNoticeRepository.GetById(command.publicNoticeId);
            var exam = publicNotice?.Exams.FirstOrDefault(e => e.Id == command.examId);

            if (publicNotice == null)
            {
                AddError(QuestionErrors.PublicNoticeNotFound);
                return Result();
            }            

            await using var examStream = command.examFile.OpenReadStream();
            var examUpload = await _fileStorage.UploadAsync(
                publicNotice.BuildExamFilePath(command.examId),
                examStream,
                FileSignature.Pdf,
                cancellationToken);
            if (!examUpload.Success)
            {
                AddError(QuestionErrors.StorageUploadFailed);
                return Result();
            }

            await using var answerKeyStream = command.answerKeyFile.OpenReadStream();
            var answerKeyUpload = await _fileStorage.UploadAsync(
                publicNotice.BuildAnswerKeyPath(command.examId),
                answerKeyStream,
                FileSignature.Pdf,
                cancellationToken);
            if (!answerKeyUpload.Success)
            {
                AddError(QuestionErrors.StorageUploadFailed);
                return Result();
            }

            var examFile = _fileStorage.GetPublicUrl(examUpload.Data!);
            var answerKeyFile = _fileStorage.GetPublicUrl(answerKeyUpload.Data!);
            
            if (exam != null)
            {
                exam.ExamBookletUrl = examFile;
                exam.AnswerKeyUrl = answerKeyFile;
            }

            await _publicNoticeRepository.Update(publicNotice);

            var questions = await _questionRepository.GetByExamId(command.examId);

            foreach (var question in questions)
            {
                var questionExam = question.Exams.FirstOrDefault(e => e.ExamId == command.examId);
                
                questionExam!.ExamBookletUrl = examFile;
                questionExam!.AnswerKeyUrl = answerKeyFile;

                await _questionRepository.Update(question);
            }

            return Result();
        }
    }
}

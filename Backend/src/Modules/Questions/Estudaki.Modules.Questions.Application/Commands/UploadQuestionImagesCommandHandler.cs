using Estudaki.Commons.Core.CQRS;
using Estudaki.Commons.Storage;
using Estudaki.Commons.Storage.Files;
using Estudaki.Modules.Questions.Application.Errors;
using Estudaki.Modules.Questions.Domain.Extensions;
using Estudaki.Modules.Questions.Domain.Repositories;
using FluentValidation;

namespace Estudaki.Modules.Questions.Application.Commands
{
    public class UploadQuestionImagesCommandHandler : CommandHandler, ICommandHandler<UploadQuestionImagesCommand, CommandResult>
    {
        private readonly IValidator<UploadQuestionImagesCommand> _validator;
        private readonly IPublicNoticeRepository _publicNoticeRepository;
        private readonly IFileStorage _fileStorage;

        public UploadQuestionImagesCommandHandler(IValidator<UploadQuestionImagesCommand> validator, IPublicNoticeRepository publicNoticeRepository, IFileStorage fileStorage) : base()
        {
            _validator = validator;
            _publicNoticeRepository = publicNoticeRepository;
            _fileStorage = fileStorage;
        }

        public async Task<CommandResult> HandleAsync(UploadQuestionImagesCommand command, CancellationToken cancellationToken = default)
        {
            SetValidationResult(await _validator.ValidateAsync(command, cancellationToken));
            if (!CommandResult.Success) return Result();


            var publicNotice = await _publicNoticeRepository.GetById(command.PublicNoticeId);

            if (publicNotice == null)
            {
                AddError(QuestionErrors.PublicNoticeNotFound);
                return Result();
            }

            var file = command.File;
            // The validator already checked the signature; the declared Content-Type is not trusted.
            var contentType = FileSignature.Detect(file.OpenReadStream());
            var extension = contentType switch
            {
                FileSignature.Jpeg => ".jpg",
                FileSignature.Png => ".png",
                FileSignature.WebP => ".webp",
                _ => throw new InvalidOperationException($"The validator accepted an unsupported image type: {contentType}.")
            };

            // Gerar GUID para o arquivo
            var guid = Guid.NewGuid().ToString();
            var newFileName = $"{publicNotice.GetImagesFolder()}/{guid}{extension}";

            await using var stream = file.OpenReadStream();
            var upload = await _fileStorage.UploadAsync(newFileName, stream, contentType, cancellationToken);
            if (!upload.Success)
            {
                AddError(QuestionErrors.StorageUploadFailed);
                return Result();
            }

            return Result(new { fileUrl = _fileStorage.GetPublicUrl(upload.Data!) });
        }
    }
}

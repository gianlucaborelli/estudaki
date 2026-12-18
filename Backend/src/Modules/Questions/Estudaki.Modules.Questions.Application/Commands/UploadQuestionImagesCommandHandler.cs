using Estudaki.Commons.Core.CQRS;
using Estudaki.Commons.Core.Storage;
using Estudaki.Modules.Questions.Domain.Extensions;
using Estudaki.Modules.Questions.Domain.Repositories;
using FluentValidation;

namespace Estudaki.Modules.Questions.Application.Commands
{
    public class UploadQuestionImagesCommandHandler : CommandHandler, ICommandHandler<UploadQuestionImagesCommand, CommandResult>
    {
        private readonly IValidator<UploadQuestionImagesCommand> _validator;
        private readonly IPublicNoticeRepository _publicNoticeRepository;
        private readonly IStorageService _storageService;

        public UploadQuestionImagesCommandHandler(IValidator<UploadQuestionImagesCommand> validator, IPublicNoticeRepository publicNoticeRepository, IStorageService storageService) : base()
        {
            _validator = validator;
            _publicNoticeRepository = publicNoticeRepository;
            _storageService = storageService;
        }

        public async Task<CommandResult> HandleAsync(UploadQuestionImagesCommand command, CancellationToken cancellationToken = default)
        {
            SetValidationResult(await _validator.ValidateAsync(command, cancellationToken));
            if (!CommandResult.Success) return Result();


            var publicNotice = await _publicNoticeRepository.GetById(command.PublicNoticeId);

            if (publicNotice == null)
            {
                AddError("Public notice not found.");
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
                _ => throw new ValidationException("Unsupported image type.")
            };

            // Gerar GUID para o arquivo
            var guid = Guid.NewGuid().ToString();
            var newFileName = $"{publicNotice.GetImagesFolder()}/{guid}{extension}";

            var imageUrl = await _storageService.UploadFileAsync(
                file.OpenReadStream(),
                newFileName,
                contentType);

            return Result(new { fileUrl = imageUrl});
        }
    }
}

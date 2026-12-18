using Estudaki.Commons.Core.CQRS;
using Estudaki.Commons.Storage.Files;
using Estudaki.Modules.Questions.Domain.Extensions;
using Estudaki.Modules.Questions.Domain.Repositories;

namespace Estudaki.Modules.Questions.Application.Queries.GetImageListByPublicNoticeId;

public class GetImageListByPublicNoticeIdQueryHandler : IQueryHandler<GetImageListByPublicNoticeIdQuery, List<string>>
{
    private readonly IFileStorage _fileStorage;
    private readonly IPublicNoticeRepository _publicNoticeRepository;

    public GetImageListByPublicNoticeIdQueryHandler(IFileStorage fileStorage, IPublicNoticeRepository publicNoticeRepository)
    {
        _fileStorage = fileStorage;
        _publicNoticeRepository = publicNoticeRepository;
    }

    public async Task<List<string>> HandleAsync(GetImageListByPublicNoticeIdQuery query, CancellationToken cancellationToken = default)
    {
        var publicNotice = await _publicNoticeRepository.GetById(query.PublicNoticeId);
        if (publicNotice == null) return [];
        var images = await _fileStorage.ListKeysAsync(publicNotice.GetImagesFolder(), cancellationToken);
        if (!images.Success) return [];

        return images.Data!
            .Select(_fileStorage.GetPublicUrl)
            .ToList();
    }
}

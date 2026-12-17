using Estudaki.Commons.Core.CQRS;
using Estudaki.Commons.Core.Storage;
using Estudaki.Modules.Questions.Application.DTOs;
using Estudaki.Modules.Questions.Application.Mappers;
using Estudaki.Modules.Questions.Domain.Common;
using Estudaki.Modules.Questions.Domain.Repositories;

namespace Estudaki.Modules.Questions.Application.Queries.GetPublicNoticeList
{
    public class GetPublicNoticeListQueryHandler(
         IPublicNoticeRepository publicNoticeRepository,
         IQuestionRepository questionRepository,
         IStorageService storageService) : IQueryHandler<GetPublicNoticeListQuery, PagedResult<PublicNoticeDto>>
    {
        private readonly IPublicNoticeRepository _publicNoticeRepository = publicNoticeRepository;
        private readonly IStorageService _storageService = storageService;

        public async Task<PagedResult<PublicNoticeDto>> HandleAsync(GetPublicNoticeListQuery query, CancellationToken cancellationToken = default)
        {
            var publicNotices = await _publicNoticeRepository.GetPublicNoticesByFilters(query.Page, query.PageSize, query.Search, query.Category, query.SortLabel, query.SortDirection);
            var items = publicNotices.items.ToDtoList(_storageService);
            var counts = await questionRepository.CountPublicationByPublicNoticeAsync(
                items.Select(item => item.Id).ToList(), cancellationToken);
            foreach (var item in items)
            {
                var count = counts.GetValueOrDefault(item.Id) ?? new(0, 0);
                item.QuestionCount = count.Total;
                item.QuestionsWithoutIndexNow = count.WithoutIndexNow;
            }

            var pagedResult = new PagedResult<PublicNoticeDto>
            {
                Items = items,
                PageNumber = query.Page,
                PageSize = query.PageSize,
                TotalItems = publicNotices.totalItems
            };
            return pagedResult;
        }
    }
}

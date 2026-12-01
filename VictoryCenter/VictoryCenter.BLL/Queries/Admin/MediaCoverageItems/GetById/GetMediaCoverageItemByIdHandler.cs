using AutoMapper;
using FluentResults;
using MediatR;
using Microsoft.EntityFrameworkCore;
using VictoryCenter.BLL.DTOs.Admin.MediaCoverageItems;
using VictoryCenter.BLL.Errors;
using VictoryCenter.DAL.Entities;
using VictoryCenter.DAL.Repositories.Interfaces.Base;
using VictoryCenter.DAL.Repositories.Options;

namespace VictoryCenter.BLL.Queries.Admin.MediaCoverageItems.GetById;

public class GetMediaCoverageItemByIdHandler
    : IRequestHandler<GetMediaCoverageItemByIdQuery, Result<MediaCoverageItemDto>>
{
    private readonly IMapper _mapper;
    private readonly IRepositoryWrapper _repositoryWrapper;

    public GetMediaCoverageItemByIdHandler(IMapper mapper, IRepositoryWrapper repositoryWrapper)
    {
        _mapper = mapper;
        _repositoryWrapper = repositoryWrapper;
    }

    public async Task<Result<MediaCoverageItemDto>> Handle(
        GetMediaCoverageItemByIdQuery request,
        CancellationToken cancellationToken)
    {
        var item = await _repositoryWrapper.MediaCoverageItemsRepository.GetFirstOrDefaultAsync(
            new QueryOptions<MediaCoverageItem>
            {
                Filter = entity => entity.Id == request.Id,
                Include = query => query
                    .AsSplitQuery()
                    .Include(entity => entity.Image)
                    .Include(entity => entity.Localizations)
                        .ThenInclude(localization => localization.Language),
                AsNoTracking = true
            });

        return item is null
            ? Result.Fail<MediaCoverageItemDto>(NotFoundErrors.NotFound(request.Id, typeof(MediaCoverageItem)))
            : Result.Ok(_mapper.Map<MediaCoverageItemDto>(item));
    }
}

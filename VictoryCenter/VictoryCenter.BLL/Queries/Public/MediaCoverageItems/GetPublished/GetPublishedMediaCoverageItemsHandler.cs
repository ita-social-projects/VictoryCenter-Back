using AutoMapper;
using FluentResults;
using MediatR;
using Microsoft.EntityFrameworkCore;
using VictoryCenter.BLL.DTOs.Public.MediaCoverageItems;
using VictoryCenter.DAL.Entities;
using VictoryCenter.DAL.Enums;
using VictoryCenter.DAL.Repositories.Interfaces.Base;
using VictoryCenter.DAL.Repositories.Options;

namespace VictoryCenter.BLL.Queries.Public.MediaCoverageItems.GetPublished;

public class GetPublishedMediaCoverageItemsHandler
    : IRequestHandler<GetPublishedMediaCoverageItemsQuery, Result<List<PublishedMediaCoverageItemDto>>>
{
    private readonly IMapper _mapper;
    private readonly IRepositoryWrapper _repositoryWrapper;

    public GetPublishedMediaCoverageItemsHandler(IMapper mapper, IRepositoryWrapper repositoryWrapper)
    {
        _mapper = mapper;
        _repositoryWrapper = repositoryWrapper;
    }

    public async Task<Result<List<PublishedMediaCoverageItemDto>>> Handle(
        GetPublishedMediaCoverageItemsQuery request,
        CancellationToken cancellationToken)
    {
        var items = await _repositoryWrapper.MediaCoverageItemsRepository.GetAllAsync(
            new QueryOptions<MediaCoverageItem>
            {
                Filter = item => item.Status == Status.Published,
                OrderByASC = item => item.Priority,
                Include = query => query
                    .AsSplitQuery()
                    .Include(item => item.Image)
                    .Include(item => item.Localizations)
                        .ThenInclude(localization => localization.Language),
                AsNoTracking = true
            });

        return Result.Ok(_mapper.Map<List<PublishedMediaCoverageItemDto>>(items));
    }
}

using AutoMapper;
using FluentResults;
using MediatR;
using Microsoft.EntityFrameworkCore;
using VictoryCenter.BLL.DTOs.Admin.Localization.MediaCoverageItems;
using VictoryCenter.BLL.Errors;
using VictoryCenter.DAL.Entities;
using VictoryCenter.DAL.Entities.Localization;
using VictoryCenter.DAL.Repositories.Interfaces.Base;
using VictoryCenter.DAL.Repositories.Options;

namespace VictoryCenter.BLL.Queries.Admin.Localization.MediaCoverageItems.GetByEntityId;

public class GetMediaCoverageItemLocalizationsByEntityIdHandler
    : IRequestHandler<GetMediaCoverageItemLocalizationsByEntityIdQuery, Result<List<MediaCoverageItemLocalizationDto>>>
{
    private readonly IMapper _mapper;
    private readonly IRepositoryWrapper _repositoryWrapper;

    public GetMediaCoverageItemLocalizationsByEntityIdHandler(IMapper mapper, IRepositoryWrapper repositoryWrapper)
    {
        _mapper = mapper;
        _repositoryWrapper = repositoryWrapper;
    }

    public async Task<Result<List<MediaCoverageItemLocalizationDto>>> Handle(
        GetMediaCoverageItemLocalizationsByEntityIdQuery request,
        CancellationToken cancellationToken)
    {
        if (!await _repositoryWrapper.MediaCoverageItemsRepository.ExistsAsync(item => item.Id == request.EntityId))
        {
            return Result.Fail<List<MediaCoverageItemLocalizationDto>>(
                NotFoundErrors.NotFound(request.EntityId, typeof(MediaCoverageItem)));
        }

        var localizations = await _repositoryWrapper.MediaCoverageItemLocalizationsRepository.GetAllAsync(
            new QueryOptions<MediaCoverageItemLocalization>
            {
                Filter = localization => localization.EntityId == request.EntityId,
                Include = query => query.Include(localization => localization.Language),
                OrderByASC = localization => localization.Language.Code,
                AsNoTracking = true
            });

        return Result.Ok(_mapper.Map<List<MediaCoverageItemLocalizationDto>>(localizations));
    }
}

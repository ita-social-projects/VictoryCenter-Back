using AutoMapper;
using FluentResults;
using MediatR;
using Microsoft.EntityFrameworkCore;
using VictoryCenter.BLL.DTOs.Admin.Localization.ScientificPublications;
using VictoryCenter.BLL.Errors;
using VictoryCenter.DAL.Entities;
using VictoryCenter.DAL.Entities.Localization;
using VictoryCenter.DAL.Enums;
using VictoryCenter.DAL.Repositories.Interfaces.Base;
using VictoryCenter.DAL.Repositories.Options;

namespace VictoryCenter.BLL.Queries.Admin.Localization.ScientificPublications.GetByEntityId;

public class GetScientificPublicationLocalizationsByEntityIdHandler
    : IRequestHandler<GetScientificPublicationLocalizationsByEntityIdQuery, Result<List<ScientificPublicationLocalizationDto>>>
{
    private readonly IMapper _mapper;
    private readonly IRepositoryWrapper _repositoryWrapper;

    public GetScientificPublicationLocalizationsByEntityIdHandler(IMapper mapper, IRepositoryWrapper repositoryWrapper)
    {
        _mapper = mapper;
        _repositoryWrapper = repositoryWrapper;
    }

    public async Task<Result<List<ScientificPublicationLocalizationDto>>> Handle(
        GetScientificPublicationLocalizationsByEntityIdQuery request,
        CancellationToken cancellationToken)
    {
        var onlyPublished = request.Scope == LocalizationReadScope.Published;

        if (!await _repositoryWrapper.ScientificPublicationsRepository.ExistsAsync(
                item => item.Id == request.EntityId && (!onlyPublished || item.Status == Status.Published)))
        {
            return Result.Fail<List<ScientificPublicationLocalizationDto>>(
                NotFoundErrors.NotFound(request.EntityId, typeof(ScientificPublication)));
        }

        var localizations = await _repositoryWrapper.ScientificPublicationLocalizationsRepository.GetAllAsync(
            new QueryOptions<ScientificPublicationLocalization>
            {
                Filter = localization => localization.EntityId == request.EntityId,
                Include = query => query.Include(localization => localization.Language),
                OrderByASC = localization => localization.Language.Code,
                AsNoTracking = true
            });

        return Result.Ok(_mapper.Map<List<ScientificPublicationLocalizationDto>>(localizations));
    }
}

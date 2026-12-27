using AutoMapper;
using FluentResults;
using MediatR;
using Microsoft.EntityFrameworkCore;
using VictoryCenter.BLL.DTOs.Admin.Localization.ScientificPublications;
using VictoryCenter.DAL.Entities.Localization;
using VictoryCenter.DAL.Enums;
using VictoryCenter.DAL.Repositories.Interfaces.Base;
using VictoryCenter.DAL.Repositories.Options;

namespace VictoryCenter.BLL.Queries.Admin.Localization.ScientificPublications.GetByLanguageId;

public class GetScientificPublicationLocalizationsByLanguageIdHandler
    : IRequestHandler<GetScientificPublicationLocalizationsByLanguageIdQuery, Result<List<ScientificPublicationLocalizationDto>>>
{
    private readonly IMapper _mapper;
    private readonly IRepositoryWrapper _repositoryWrapper;

    public GetScientificPublicationLocalizationsByLanguageIdHandler(IMapper mapper, IRepositoryWrapper repositoryWrapper)
    {
        _mapper = mapper;
        _repositoryWrapper = repositoryWrapper;
    }

    public async Task<Result<List<ScientificPublicationLocalizationDto>>> Handle(
        GetScientificPublicationLocalizationsByLanguageIdQuery request,
        CancellationToken cancellationToken)
    {
        var onlyPublished = request.Scope == LocalizationReadScope.Published;

        var localizations = await _repositoryWrapper.ScientificPublicationLocalizationsRepository.GetAllAsync(
            new QueryOptions<ScientificPublicationLocalization>
            {
                Filter = localization => localization.LanguageId == request.LanguageId
                    && (!onlyPublished || localization.Entity.Status == Status.Published),
                Include = query => query.Include(localization => localization.Language),
                OrderByASC = localization => localization.Entity.Priority,
                AsNoTracking = true
            });

        return Result.Ok(_mapper.Map<List<ScientificPublicationLocalizationDto>>(localizations));
    }
}

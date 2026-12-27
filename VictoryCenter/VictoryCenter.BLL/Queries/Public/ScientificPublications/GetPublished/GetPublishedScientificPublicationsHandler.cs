using AutoMapper;
using FluentResults;
using MediatR;
using Microsoft.EntityFrameworkCore;
using VictoryCenter.BLL.DTOs.Public.ScientificPublications;
using VictoryCenter.DAL.Entities;
using VictoryCenter.DAL.Enums;
using VictoryCenter.DAL.Repositories.Interfaces.Base;
using VictoryCenter.DAL.Repositories.Options;

namespace VictoryCenter.BLL.Queries.Public.ScientificPublications.GetPublished;

public class GetPublishedScientificPublicationsHandler
    : IRequestHandler<GetPublishedScientificPublicationsQuery, Result<List<PublishedScientificPublicationDto>>>
{
    private readonly IMapper _mapper;
    private readonly IRepositoryWrapper _repositoryWrapper;

    public GetPublishedScientificPublicationsHandler(IMapper mapper, IRepositoryWrapper repositoryWrapper)
    {
        _mapper = mapper;
        _repositoryWrapper = repositoryWrapper;
    }

    public async Task<Result<List<PublishedScientificPublicationDto>>> Handle(
        GetPublishedScientificPublicationsQuery request,
        CancellationToken cancellationToken)
    {
        var languageId = request.LanguageId;

        var items = await _repositoryWrapper.ScientificPublicationsRepository.GetAllAsync(
            new QueryOptions<ScientificPublication>
            {
                Filter = item => item.Status == Status.Published,
                OrderByASC = item => item.Priority,
                Include = query => query
                    .AsSplitQuery()
                    .Include(item => item.Localizations.Where(
                        localization => languageId == null || localization.LanguageId == languageId))
                        .ThenInclude(localization => localization.Language),
                AsNoTracking = true
            });

        return Result.Ok(_mapper.Map<List<PublishedScientificPublicationDto>>(items));
    }
}

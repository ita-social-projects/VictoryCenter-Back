using System.Linq.Expressions;
using AutoMapper;
using FluentResults;
using MediatR;
using Microsoft.EntityFrameworkCore;
using VictoryCenter.BLL.DTOs.Admin.ScientificPublications;
using VictoryCenter.BLL.Enums;
using VictoryCenter.DAL.Entities;
using VictoryCenter.DAL.Enums;
using VictoryCenter.DAL.Repositories.Interfaces.Base;
using VictoryCenter.DAL.Repositories.Options;

namespace VictoryCenter.BLL.Queries.Admin.ScientificPublications.GetAll;

public class GetAllScientificPublicationsHandler
    : IRequestHandler<GetAllScientificPublicationsQuery, Result<IEnumerable<ScientificPublicationDto>>>
{
    private readonly IMapper _mapper;
    private readonly IRepositoryWrapper _repositoryWrapper;

    public GetAllScientificPublicationsHandler(IMapper mapper, IRepositoryWrapper repositoryWrapper)
    {
        _mapper = mapper;
        _repositoryWrapper = repositoryWrapper;
    }

    public async Task<Result<IEnumerable<ScientificPublicationDto>>> Handle(
        GetAllScientificPublicationsQuery request,
        CancellationToken cancellationToken)
    {
        var translationStatusFilter = request.TranslationStatusFilter;

        var translationLanguageCount = await _repositoryWrapper.LocalizationLanguagesRepository.CountAsync() - 1;

        Expression<Func<ScientificPublication, bool>> filter = item =>
            translationStatusFilter == null ||
            translationStatusFilter == TranslationStatusFilter.All ||
            (translationStatusFilter == TranslationStatusFilter.Outdated &&
                item.Localizations.Any(l => l.TranslationStatus == TranslationStatus.Outdated)) ||
            (translationStatusFilter == TranslationStatusFilter.Missing &&
                item.Localizations.Count < translationLanguageCount);

        var items = await _repositoryWrapper.ScientificPublicationsRepository.GetAllAsync(
            new QueryOptions<ScientificPublication>
            {
                AsNoTracking = true,
                OrderByASC = item => item.Priority,
                Include = query => query
                    .AsSplitQuery()
                    .Include(item => item.Localizations)
                        .ThenInclude(localization => localization.Language),
                Filter = filter
            });

        return Result.Ok(_mapper.Map<IEnumerable<ScientificPublicationDto>>(items));
    }
}

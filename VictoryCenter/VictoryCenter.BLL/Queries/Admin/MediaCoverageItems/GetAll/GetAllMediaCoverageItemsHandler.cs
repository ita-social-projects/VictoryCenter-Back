using System.Linq.Expressions;
using AutoMapper;
using FluentResults;
using MediatR;
using Microsoft.EntityFrameworkCore;
using VictoryCenter.BLL.DTOs.Admin.MediaCoverageItems;
using VictoryCenter.BLL.Enums;
using VictoryCenter.DAL.Entities;
using VictoryCenter.DAL.Enums;
using VictoryCenter.DAL.Repositories.Interfaces.Base;
using VictoryCenter.DAL.Repositories.Options;

namespace VictoryCenter.BLL.Queries.Admin.MediaCoverageItems.GetAll;

public class GetAllMediaCoverageItemsHandler
    : IRequestHandler<GetAllMediaCoverageItemsQuery, Result<IEnumerable<MediaCoverageItemDto>>>
{
    private readonly IMapper _mapper;
    private readonly IRepositoryWrapper _repositoryWrapper;

    public GetAllMediaCoverageItemsHandler(IMapper mapper, IRepositoryWrapper repositoryWrapper)
    {
        _mapper = mapper;
        _repositoryWrapper = repositoryWrapper;
    }

    public async Task<Result<IEnumerable<MediaCoverageItemDto>>> Handle(
        GetAllMediaCoverageItemsQuery request,
        CancellationToken cancellationToken)
    {
        var translationStatusFilter = request.TranslationStatusFilter;

        // The default language is stored on the entity itself, so it is not counted as a translation.
        var translationLanguageCount = await _repositoryWrapper.LocalizationLanguagesRepository.CountAsync() - 1;

        Expression<Func<MediaCoverageItem, bool>> filter = item =>
            translationStatusFilter == null ||
            translationStatusFilter == TranslationStatusFilter.All ||
            (translationStatusFilter == TranslationStatusFilter.Outdated &&
                item.Localizations.Any(l => l.TranslationStatus == TranslationStatus.Outdated)) ||
            (translationStatusFilter == TranslationStatusFilter.Missing &&
                item.Localizations.Count < translationLanguageCount);

        var items = await _repositoryWrapper.MediaCoverageItemsRepository.GetAllAsync(
            new QueryOptions<MediaCoverageItem>
            {
                AsNoTracking = true,
                OrderByASC = item => item.Priority,
                Include = query => query
                    .AsSplitQuery()
                    .Include(item => item.Image)
                    .Include(item => item.Localizations)
                        .ThenInclude(localization => localization.Language),
                Filter = filter
            });

        return Result.Ok(_mapper.Map<IEnumerable<MediaCoverageItemDto>>(items));
    }
}

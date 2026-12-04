using AutoMapper;
using FluentResults;
using MediatR;
using Microsoft.EntityFrameworkCore;
using VictoryCenter.BLL.DTOs.Public.EventNews;
using VictoryCenter.BLL.Errors;
using VictoryCenter.DAL.Entities;
using VictoryCenter.DAL.Enums;
using VictoryCenter.DAL.Repositories.Interfaces.Base;
using VictoryCenter.DAL.Repositories.Options;
using EventNewsEntity = VictoryCenter.DAL.Entities.EventNews;

namespace VictoryCenter.BLL.Queries.Public.EventNews.GetPublishedBySlug;

public class GetPublishedEventNewsBySlugHandler
    : IRequestHandler<GetPublishedEventNewsBySlugQuery, Result<PublishedEventNewsDetailsDto>>
{
    private readonly IMapper _mapper;
    private readonly IRepositoryWrapper _repositoryWrapper;

    public GetPublishedEventNewsBySlugHandler(IMapper mapper, IRepositoryWrapper repositoryWrapper)
    {
        _mapper = mapper;
        _repositoryWrapper = repositoryWrapper;
    }

    public async Task<Result<PublishedEventNewsDetailsDto>> Handle(
        GetPublishedEventNewsBySlugQuery request,
        CancellationToken cancellationToken)
    {
        var intro = await _repositoryWrapper.EventsIntroSectionsRepository.GetFirstOrDefaultAsync(
            new QueryOptions<EventsIntroSection> { AsNoTracking = true });

        if (intro is { IsEventsSectionHidden: true })
        {
            return Result.Fail<PublishedEventNewsDetailsDto>(NotFoundErrors.NotFound());
        }

        var queryOptions = new QueryOptions<EventNewsEntity>
        {
            Filter = eventNews =>
                eventNews.Slug == request.Slug &&
                eventNews.Status == Status.Published,
            Include = eventNews => eventNews
                .Include(e => e.Category)
                    .ThenInclude(category => category.Localizations)
                        .ThenInclude(localization => localization.Language)
                .Include(e => e.PreviewImage)
                .Include(e => e.BackgroundImage)
                .Include(e => e.Localizations)
                    .ThenInclude(l => l.Language),
            AsSplitQuery = true,
            AsNoTracking = true,
        };

        var eventNews = await _repositoryWrapper.EventNewsRepository.GetFirstOrDefaultAsync(queryOptions);

        if (eventNews is null)
        {
            return Result.Fail<PublishedEventNewsDetailsDto>(
                new NotFoundError($"Published event news with slug '{request.Slug}' was not found"));
        }

        return Result.Ok(_mapper.Map<PublishedEventNewsDetailsDto>(eventNews));
    }
}

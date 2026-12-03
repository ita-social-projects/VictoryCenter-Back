using AutoMapper;
using FluentResults;
using MediatR;
using Microsoft.EntityFrameworkCore;
using VictoryCenter.BLL.Constants;
using VictoryCenter.BLL.DTOs.Admin.Localization.MediaCoverageItems;
using VictoryCenter.BLL.Errors;
using VictoryCenter.DAL.Entities.Localization;
using VictoryCenter.DAL.Enums;
using VictoryCenter.DAL.Repositories.Interfaces.Base;
using VictoryCenter.DAL.Repositories.Options;

namespace VictoryCenter.BLL.Commands.Admin.Localization.MediaCoverageItems.Update;

public class UpdateMediaCoverageItemLocalizationHandler
    : IRequestHandler<UpdateMediaCoverageItemLocalizationCommand, Result<MediaCoverageItemLocalizationDto>>
{
    private readonly IMapper _mapper;
    private readonly IRepositoryWrapper _repositoryWrapper;

    public UpdateMediaCoverageItemLocalizationHandler(IMapper mapper, IRepositoryWrapper repositoryWrapper)
    {
        _mapper = mapper;
        _repositoryWrapper = repositoryWrapper;
    }

    public async Task<Result<MediaCoverageItemLocalizationDto>> Handle(
        UpdateMediaCoverageItemLocalizationCommand request,
        CancellationToken cancellationToken)
    {
        var localization = await _repositoryWrapper.MediaCoverageItemLocalizationsRepository.GetFirstOrDefaultAsync(
            new QueryOptions<MediaCoverageItemLocalization>
            {
                Filter = entity => entity.EntityId == request.EntityId && entity.LanguageId == request.LanguageId,
                Include = query => query.Include(entity => entity.Language),
                AsNoTracking = false
            });

        if (localization is null)
        {
            return Result.Fail<MediaCoverageItemLocalizationDto>(NotFoundErrors.NotFound(
                (request.EntityId, request.LanguageId),
                typeof(MediaCoverageItemLocalization)));
        }

        var normalizedAltText = request.Localization.AltText.Trim();

        if (string.Equals(localization.AltText, normalizedAltText, StringComparison.Ordinal)
            && localization.TranslationStatus == TranslationStatus.Relevant)
        {
            return Result.Ok(_mapper.Map<MediaCoverageItemLocalizationDto>(localization));
        }

        localization.AltText = normalizedAltText;
        localization.TranslationStatus = TranslationStatus.Relevant;

        try
        {
            if (await _repositoryWrapper.SaveChangesAsync() > 0)
            {
                return Result.Ok(_mapper.Map<MediaCoverageItemLocalizationDto>(localization));
            }
        }
        catch (DbUpdateConcurrencyException)
        {
            return Result.Fail<MediaCoverageItemLocalizationDto>(NotFoundErrors.NotFound(
                (request.EntityId, request.LanguageId),
                typeof(MediaCoverageItemLocalization)));
        }

        return Result.Fail<MediaCoverageItemLocalizationDto>(
            ErrorMessagesConstants.FailedToUpdateEntity(typeof(MediaCoverageItemLocalization)));
    }
}

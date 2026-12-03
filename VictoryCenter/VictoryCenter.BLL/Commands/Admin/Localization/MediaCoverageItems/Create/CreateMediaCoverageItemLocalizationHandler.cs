using FluentResults;
using MediatR;
using Microsoft.EntityFrameworkCore;
using VictoryCenter.BLL.Constants;
using VictoryCenter.BLL.DTOs.Admin.Localization.MediaCoverageItems;
using VictoryCenter.BLL.DTOs.Common;
using VictoryCenter.BLL.Errors;
using VictoryCenter.BLL.Helpers;
using VictoryCenter.DAL.Entities;
using VictoryCenter.DAL.Entities.Localization;
using VictoryCenter.DAL.Enums;
using VictoryCenter.DAL.Repositories.Interfaces.Base;
using VictoryCenter.DAL.Repositories.Options;

namespace VictoryCenter.BLL.Commands.Admin.Localization.MediaCoverageItems.Create;

public class CreateMediaCoverageItemLocalizationHandler
    : IRequestHandler<CreateMediaCoverageItemLocalizationCommand, Result<MediaCoverageItemLocalizationDto>>
{
    private readonly IRepositoryWrapper _repositoryWrapper;
    private readonly TimeProvider _timeProvider;

    public CreateMediaCoverageItemLocalizationHandler(IRepositoryWrapper repositoryWrapper, TimeProvider timeProvider)
    {
        _repositoryWrapper = repositoryWrapper;
        _timeProvider = timeProvider;
    }

    public async Task<Result<MediaCoverageItemLocalizationDto>> Handle(
        CreateMediaCoverageItemLocalizationCommand request,
        CancellationToken cancellationToken)
    {
        var dto = request.Localization;

        if (!await _repositoryWrapper.MediaCoverageItemsRepository.ExistsAsync(item => item.Id == dto.EntityId))
        {
            return Result.Fail<MediaCoverageItemLocalizationDto>(
                NotFoundErrors.NotFound(dto.EntityId, typeof(MediaCoverageItem)));
        }

        var language = await _repositoryWrapper.LocalizationLanguagesRepository.GetFirstOrDefaultAsync(
            new QueryOptions<LocalizationLanguage>
            {
                Filter = entity => entity.Id == dto.LanguageId,
                AsNoTracking = true
            });

        if (language is null)
        {
            return Result.Fail<MediaCoverageItemLocalizationDto>(
                NotFoundErrors.NotFound(dto.LanguageId, typeof(LocalizationLanguage)));
        }

        if (await _repositoryWrapper.MediaCoverageItemLocalizationsRepository.ExistsAsync(
                localization => localization.EntityId == dto.EntityId && localization.LanguageId == dto.LanguageId))
        {
            return Result.Fail<MediaCoverageItemLocalizationDto>(MediaCoverageItemConstants.LocalizationAlreadyExists);
        }

        var newLocalization = new MediaCoverageItemLocalization
        {
            EntityId = dto.EntityId,
            LanguageId = dto.LanguageId,
            AltText = dto.AltText.Trim(),
            TranslationStatus = TranslationStatus.Relevant,
            CreatedAt = _timeProvider.GetUtcNow()
        };

        await _repositoryWrapper.MediaCoverageItemLocalizationsRepository.CreateAsync(newLocalization);

        try
        {
            if (await _repositoryWrapper.SaveChangesAsync() > 0)
            {
                return Result.Ok(new MediaCoverageItemLocalizationDto
                {
                    EntityId = newLocalization.EntityId,
                    Language = new LocalizationInfoDto
                    {
                        Id = language.Id,
                        Code = language.Code
                    },
                    AltText = newLocalization.AltText,
                    TranslationStatus = newLocalization.TranslationStatus
                });
            }
        }
        catch (DbUpdateException exception) when (exception.IsUniqueConstraintException())
        {
            return Result.Fail<MediaCoverageItemLocalizationDto>(MediaCoverageItemConstants.LocalizationAlreadyExists);
        }

        return Result.Fail<MediaCoverageItemLocalizationDto>(
            ErrorMessagesConstants.FailedToCreateEntity(typeof(MediaCoverageItemLocalization)));
    }
}

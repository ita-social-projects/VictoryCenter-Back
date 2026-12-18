using FluentResults;
using MediatR;
using Microsoft.EntityFrameworkCore;
using VictoryCenter.BLL.Constants;
using VictoryCenter.BLL.DTOs.Admin.Localization.ScientificPublications;
using VictoryCenter.BLL.DTOs.Common;
using VictoryCenter.BLL.Errors;
using VictoryCenter.BLL.Helpers;
using VictoryCenter.DAL.Entities;
using VictoryCenter.DAL.Entities.Localization;
using VictoryCenter.DAL.Enums;
using VictoryCenter.DAL.Repositories.Interfaces.Base;
using VictoryCenter.DAL.Repositories.Options;

namespace VictoryCenter.BLL.Commands.Admin.Localization.ScientificPublications.Create;

public class CreateScientificPublicationLocalizationHandler
    : IRequestHandler<CreateScientificPublicationLocalizationCommand, Result<ScientificPublicationLocalizationDto>>
{
    private readonly IRepositoryWrapper _repositoryWrapper;
    private readonly TimeProvider _timeProvider;

    public CreateScientificPublicationLocalizationHandler(IRepositoryWrapper repositoryWrapper, TimeProvider timeProvider)
    {
        _repositoryWrapper = repositoryWrapper;
        _timeProvider = timeProvider;
    }

    public async Task<Result<ScientificPublicationLocalizationDto>> Handle(
        CreateScientificPublicationLocalizationCommand request,
        CancellationToken cancellationToken)
    {
        var dto = request.Localization;

        if (!await _repositoryWrapper.ScientificPublicationsRepository.ExistsAsync(item => item.Id == dto.EntityId))
        {
            return Result.Fail<ScientificPublicationLocalizationDto>(
                NotFoundErrors.NotFound(dto.EntityId, typeof(ScientificPublication)));
        }

        var language = await _repositoryWrapper.LocalizationLanguagesRepository.GetFirstOrDefaultAsync(
            new QueryOptions<LocalizationLanguage>
            {
                Filter = entity => entity.Id == dto.LanguageId,
                AsNoTracking = true
            });

        if (language is null)
        {
            return Result.Fail<ScientificPublicationLocalizationDto>(
                NotFoundErrors.NotFound(dto.LanguageId, typeof(LocalizationLanguage)));
        }

        if (await _repositoryWrapper.ScientificPublicationLocalizationsRepository.ExistsAsync(
                localization => localization.EntityId == dto.EntityId && localization.LanguageId == dto.LanguageId))
        {
            return Result.Fail<ScientificPublicationLocalizationDto>(ScientificPublicationConstants.LocalizationAlreadyExists);
        }

        var newLocalization = new ScientificPublicationLocalization
        {
            EntityId = dto.EntityId,
            LanguageId = dto.LanguageId,
            Title = dto.Title.Trim(),
            Description = dto.Description.Trim(),
            TranslationStatus = TranslationStatus.Relevant,
            CreatedAt = _timeProvider.GetUtcNow()
        };

        await _repositoryWrapper.ScientificPublicationLocalizationsRepository.CreateAsync(newLocalization);

        try
        {
            if (await _repositoryWrapper.SaveChangesAsync() > 0)
            {
                return Result.Ok(new ScientificPublicationLocalizationDto
                {
                    EntityId = newLocalization.EntityId,
                    Language = new LocalizationInfoDto
                    {
                        Id = language.Id,
                        Code = language.Code
                    },
                    Title = newLocalization.Title,
                    Description = newLocalization.Description,
                    TranslationStatus = newLocalization.TranslationStatus
                });
            }
        }
        catch (DbUpdateException exception) when (exception.IsUniqueConstraintException())
        {
            return Result.Fail<ScientificPublicationLocalizationDto>(ScientificPublicationConstants.LocalizationAlreadyExists);
        }

        return Result.Fail<ScientificPublicationLocalizationDto>(
            ErrorMessagesConstants.FailedToCreateEntity(typeof(ScientificPublicationLocalization)));
    }
}

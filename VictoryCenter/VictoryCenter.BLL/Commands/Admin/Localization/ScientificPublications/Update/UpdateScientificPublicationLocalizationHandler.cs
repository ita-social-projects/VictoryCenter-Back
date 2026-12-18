using AutoMapper;
using FluentResults;
using MediatR;
using Microsoft.EntityFrameworkCore;
using VictoryCenter.BLL.Constants;
using VictoryCenter.BLL.DTOs.Admin.Localization.ScientificPublications;
using VictoryCenter.BLL.Errors;
using VictoryCenter.DAL.Entities.Localization;
using VictoryCenter.DAL.Enums;
using VictoryCenter.DAL.Repositories.Interfaces.Base;
using VictoryCenter.DAL.Repositories.Options;

namespace VictoryCenter.BLL.Commands.Admin.Localization.ScientificPublications.Update;

public class UpdateScientificPublicationLocalizationHandler
    : IRequestHandler<UpdateScientificPublicationLocalizationCommand, Result<ScientificPublicationLocalizationDto>>
{
    private readonly IMapper _mapper;
    private readonly IRepositoryWrapper _repositoryWrapper;

    public UpdateScientificPublicationLocalizationHandler(IMapper mapper, IRepositoryWrapper repositoryWrapper)
    {
        _mapper = mapper;
        _repositoryWrapper = repositoryWrapper;
    }

    public async Task<Result<ScientificPublicationLocalizationDto>> Handle(
        UpdateScientificPublicationLocalizationCommand request,
        CancellationToken cancellationToken)
    {
        var localization = await _repositoryWrapper.ScientificPublicationLocalizationsRepository.GetFirstOrDefaultAsync(
            new QueryOptions<ScientificPublicationLocalization>
            {
                Filter = entity => entity.EntityId == request.EntityId && entity.LanguageId == request.LanguageId,
                Include = query => query.Include(entity => entity.Language),
                AsNoTracking = false
            });

        if (localization is null)
        {
            return Result.Fail<ScientificPublicationLocalizationDto>(NotFoundErrors.NotFound(
                (request.EntityId, request.LanguageId),
                typeof(ScientificPublicationLocalization)));
        }

        var normalizedTitle = request.Localization.Title.Trim();
        var normalizedDescription = request.Localization.Description.Trim();

        if (string.Equals(localization.Title, normalizedTitle, StringComparison.Ordinal)
            && string.Equals(localization.Description, normalizedDescription, StringComparison.Ordinal)
            && localization.TranslationStatus == TranslationStatus.Relevant)
        {
            return Result.Ok(_mapper.Map<ScientificPublicationLocalizationDto>(localization));
        }

        localization.Title = normalizedTitle;
        localization.Description = normalizedDescription;
        localization.TranslationStatus = TranslationStatus.Relevant;

        try
        {
            if (await _repositoryWrapper.SaveChangesAsync() > 0)
            {
                return Result.Ok(_mapper.Map<ScientificPublicationLocalizationDto>(localization));
            }
        }
        catch (DbUpdateConcurrencyException)
        {
            return Result.Fail<ScientificPublicationLocalizationDto>(NotFoundErrors.NotFound(
                (request.EntityId, request.LanguageId),
                typeof(ScientificPublicationLocalization)));
        }

        return Result.Fail<ScientificPublicationLocalizationDto>(
            ErrorMessagesConstants.FailedToUpdateEntity(typeof(ScientificPublicationLocalization)));
    }
}

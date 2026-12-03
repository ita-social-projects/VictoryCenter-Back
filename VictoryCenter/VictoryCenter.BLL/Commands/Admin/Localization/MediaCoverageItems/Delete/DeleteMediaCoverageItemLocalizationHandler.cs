using FluentResults;
using MediatR;
using Microsoft.EntityFrameworkCore;
using VictoryCenter.BLL.Constants;
using VictoryCenter.BLL.DTOs.Admin.Localization.MediaCoverageItems;
using VictoryCenter.BLL.Errors;
using VictoryCenter.DAL.Entities.Localization;
using VictoryCenter.DAL.Repositories.Interfaces.Base;
using VictoryCenter.DAL.Repositories.Options;

namespace VictoryCenter.BLL.Commands.Admin.Localization.MediaCoverageItems.Delete;

public class DeleteMediaCoverageItemLocalizationHandler
    : IRequestHandler<DeleteMediaCoverageItemLocalizationCommand, Result<DeleteMediaCoverageItemLocalizationDto>>
{
    private readonly IRepositoryWrapper _repositoryWrapper;

    public DeleteMediaCoverageItemLocalizationHandler(IRepositoryWrapper repositoryWrapper)
    {
        _repositoryWrapper = repositoryWrapper;
    }

    public async Task<Result<DeleteMediaCoverageItemLocalizationDto>> Handle(
        DeleteMediaCoverageItemLocalizationCommand request,
        CancellationToken cancellationToken)
    {
        var localization = await _repositoryWrapper.MediaCoverageItemLocalizationsRepository.GetFirstOrDefaultAsync(
            new QueryOptions<MediaCoverageItemLocalization>
            {
                Filter = entity => entity.EntityId == request.EntityId && entity.LanguageId == request.LanguageId
            });

        if (localization is null)
        {
            return Result.Fail<DeleteMediaCoverageItemLocalizationDto>(NotFoundErrors.NotFound(
                (request.EntityId, request.LanguageId),
                typeof(MediaCoverageItemLocalization)));
        }

        _repositoryWrapper.MediaCoverageItemLocalizationsRepository.Delete(localization);

        try
        {
            return await _repositoryWrapper.SaveChangesAsync() > 0
                ? Result.Ok(new DeleteMediaCoverageItemLocalizationDto(request.EntityId, request.LanguageId))
                : Result.Fail<DeleteMediaCoverageItemLocalizationDto>(
                    ErrorMessagesConstants.FailedToDeleteEntity(typeof(MediaCoverageItemLocalization)));
        }
        catch (DbUpdateConcurrencyException)
        {
            return Result.Fail<DeleteMediaCoverageItemLocalizationDto>(NotFoundErrors.NotFound(
                (request.EntityId, request.LanguageId),
                typeof(MediaCoverageItemLocalization)));
        }
    }
}

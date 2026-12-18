using FluentResults;
using MediatR;
using Microsoft.EntityFrameworkCore;
using VictoryCenter.BLL.Constants;
using VictoryCenter.BLL.DTOs.Admin.Localization.ScientificPublications;
using VictoryCenter.BLL.Errors;
using VictoryCenter.DAL.Entities.Localization;
using VictoryCenter.DAL.Repositories.Interfaces.Base;
using VictoryCenter.DAL.Repositories.Options;

namespace VictoryCenter.BLL.Commands.Admin.Localization.ScientificPublications.Delete;

public class DeleteScientificPublicationLocalizationHandler
    : IRequestHandler<DeleteScientificPublicationLocalizationCommand, Result<DeleteScientificPublicationLocalizationDto>>
{
    private readonly IRepositoryWrapper _repositoryWrapper;

    public DeleteScientificPublicationLocalizationHandler(IRepositoryWrapper repositoryWrapper)
    {
        _repositoryWrapper = repositoryWrapper;
    }

    public async Task<Result<DeleteScientificPublicationLocalizationDto>> Handle(
        DeleteScientificPublicationLocalizationCommand request,
        CancellationToken cancellationToken)
    {
        var localization = await _repositoryWrapper.ScientificPublicationLocalizationsRepository.GetFirstOrDefaultAsync(
            new QueryOptions<ScientificPublicationLocalization>
            {
                Filter = entity => entity.EntityId == request.EntityId && entity.LanguageId == request.LanguageId
            });

        if (localization is null)
        {
            return Result.Fail<DeleteScientificPublicationLocalizationDto>(NotFoundErrors.NotFound(
                (request.EntityId, request.LanguageId),
                typeof(ScientificPublicationLocalization)));
        }

        _repositoryWrapper.ScientificPublicationLocalizationsRepository.Delete(localization);

        try
        {
            return await _repositoryWrapper.SaveChangesAsync() > 0
                ? Result.Ok(new DeleteScientificPublicationLocalizationDto(request.EntityId, request.LanguageId))
                : Result.Fail<DeleteScientificPublicationLocalizationDto>(
                    ErrorMessagesConstants.FailedToDeleteEntity(typeof(ScientificPublicationLocalization)));
        }
        catch (DbUpdateConcurrencyException)
        {
            return Result.Fail<DeleteScientificPublicationLocalizationDto>(NotFoundErrors.NotFound(
                (request.EntityId, request.LanguageId),
                typeof(ScientificPublicationLocalization)));
        }
    }
}

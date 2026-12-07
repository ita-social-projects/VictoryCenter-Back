using System.Data;
using AutoMapper;
using FluentResults;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using VictoryCenter.BLL.Constants;
using VictoryCenter.BLL.DTOs.Admin.Localization.HippotherapyLandingPageParticipantsSection;
using VictoryCenter.BLL.Errors;
using VictoryCenter.BLL.Interfaces.HippotherapyLandingPages;
using VictoryCenter.BLL.Interfaces.Localization;
using VictoryCenter.DAL.Entities.Localization;
using VictoryCenter.DAL.Repositories.Interfaces.Base;
using VictoryCenter.DAL.Repositories.Options;
using HippotherapyLandingPageParticipantsSectionEntity =
    VictoryCenter.DAL.Entities.HippotherapyLandingPageContents.HippotherapyLandingPageParticipantsSection;

namespace VictoryCenter.BLL.Commands.Admin.Localization.HippotherapyLandingPageParticipantsSection.Create;

public class CreateHippotherapyLandingPageParticipantsSectionLocalizationHandler
    : IRequestHandler<CreateHippotherapyLandingPageParticipantsSectionLocalizationCommand, Result<HippotherapyLandingPageParticipantsSectionLocalizationDto>>
{
    private readonly IMapper _mapper;
    private readonly ILocalizationService<HippotherapyLandingPageParticipantsSectionEntity, HippotherapyLandingPageParticipantsSectionLocalization> _localizationService;
    private readonly IValidator<CreateHippotherapyLandingPageParticipantsSectionLocalizationCommand> _validator;
    private readonly IRepositoryWrapper _repositoryWrapper;
    private readonly IHippotherapyLandingPageParticipantCardLocalizationUpdater _cardsUpdater;

    public CreateHippotherapyLandingPageParticipantsSectionLocalizationHandler(
        IMapper mapper,
        ILocalizationService<HippotherapyLandingPageParticipantsSectionEntity, HippotherapyLandingPageParticipantsSectionLocalization> localizationService,
        IValidator<CreateHippotherapyLandingPageParticipantsSectionLocalizationCommand> validator,
        IRepositoryWrapper repositoryWrapper,
        IHippotherapyLandingPageParticipantCardLocalizationUpdater cardsUpdater)
    {
        _mapper = mapper;
        _localizationService = localizationService;
        _validator = validator;
        _repositoryWrapper = repositoryWrapper;
        _cardsUpdater = cardsUpdater;
    }

    public async Task<Result<HippotherapyLandingPageParticipantsSectionLocalizationDto>> Handle(
        CreateHippotherapyLandingPageParticipantsSectionLocalizationCommand request,
        CancellationToken cancellationToken)
    {
        try
        {
            await _validator.ValidateAndThrowAsync(request, cancellationToken);
            var dto = request.CreateHippotherapyLandingPageParticipantsSectionLocalizationDto;

            var section = await GetSectionWithCardsAsync(dto.EntityId);
            if (section is null)
            {
                return Result.Fail<HippotherapyLandingPageParticipantsSectionLocalizationDto>(
                    NotFoundErrors.NotFound(dto.EntityId, typeof(HippotherapyLandingPageParticipantsSectionEntity)));
            }

            await using var transaction = await _repositoryWrapper.BeginTransactionAsync(
                IsolationLevel.Serializable, cancellationToken);

            var entity = _mapper.Map<HippotherapyLandingPageParticipantsSectionLocalization>(dto);
            var result = await _localizationService.CreateEntityLocalizationAsync(entity);

            var cardsResult = await _cardsUpdater.UpsertCardsAsync(section, dto.Cards, dto.LanguageId);
            if (cardsResult.IsFailed)
            {
                return Result.Fail<HippotherapyLandingPageParticipantsSectionLocalizationDto>(cardsResult.Errors);
            }

            await transaction.CommitAsync(cancellationToken);

            var responseDto = _mapper.Map<HippotherapyLandingPageParticipantsSectionLocalizationDto>(result);
            responseDto.Cards = cardsResult.Value;
            return Result.Ok(responseDto);
        }
        catch (KeyNotFoundException knfex)
        {
            return Result.Fail<HippotherapyLandingPageParticipantsSectionLocalizationDto>(new NotFoundError(knfex.Message));
        }
        catch (InvalidOperationException)
        {
            return Result.Fail<HippotherapyLandingPageParticipantsSectionLocalizationDto>(
                ErrorMessagesConstants.FailedToCreateEntity(typeof(HippotherapyLandingPageParticipantsSectionLocalization)));
        }
        catch (ValidationException vex)
        {
            return Result.Fail<HippotherapyLandingPageParticipantsSectionLocalizationDto>(vex.Errors.Select(e => (IError)new ValidationError(e.PropertyName, e.ErrorMessage)));
        }
        catch (DbUpdateException)
        {
            return Result.Fail<HippotherapyLandingPageParticipantsSectionLocalizationDto>(
                ErrorMessagesConstants.FailedToCreateEntityInDatabase(typeof(HippotherapyLandingPageParticipantsSectionLocalization)));
        }
    }

    private Task<HippotherapyLandingPageParticipantsSectionEntity?> GetSectionWithCardsAsync(long sectionId)
    {
        return _repositoryWrapper.HippotherapyLandingPageParticipantsSectionsRepository
            .GetFirstOrDefaultAsync(new QueryOptions<HippotherapyLandingPageParticipantsSectionEntity>
            {
                Filter = s => s.Id == sectionId,
                Include = q => q.Include(s => s.ParticipantCards)
            });
    }
}

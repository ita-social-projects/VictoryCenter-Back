using System.Data;
using AutoMapper;
using FluentResults;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using VictoryCenter.BLL.Constants;
using VictoryCenter.BLL.DTOs.Admin.Localization.PartnerSections;
using VictoryCenter.BLL.Errors;
using VictoryCenter.BLL.Interfaces.Localization;
using VictoryCenter.BLL.Interfaces.Partners;
using VictoryCenter.DAL.Entities;
using VictoryCenter.DAL.Entities.Localization;
using VictoryCenter.DAL.Repositories.Interfaces.Base;
using VictoryCenter.DAL.Repositories.Options;

namespace VictoryCenter.BLL.Commands.Admin.Localization.PartnerSections.Create;

public class CreatePartnerSectionLocalizationHandler
    : IRequestHandler<CreatePartnerSectionLocalizationCommand, Result<PartnerSectionLocalizationDto>>
{
    private readonly IMapper _mapper;
    private readonly IValidator<CreatePartnerSectionLocalizationCommand> _validator;
    private readonly IRepositoryWrapper _repositoryWrapper;
    private readonly ILocalizationService<PartnerSection, PartnerSectionLocalization> _sectionLocalizationService;
    private readonly IPartnerSectionLocalizationUpdater _partnersUpdater;

    public CreatePartnerSectionLocalizationHandler(
        IMapper mapper,
        IValidator<CreatePartnerSectionLocalizationCommand> validator,
        IRepositoryWrapper repositoryWrapper,
        ILocalizationService<PartnerSection, PartnerSectionLocalization> sectionLocalizationService,
        IPartnerSectionLocalizationUpdater partnersUpdater)
    {
        _mapper = mapper;
        _validator = validator;
        _repositoryWrapper = repositoryWrapper;
        _sectionLocalizationService = sectionLocalizationService;
        _partnersUpdater = partnersUpdater;
    }

    public async Task<Result<PartnerSectionLocalizationDto>> Handle(CreatePartnerSectionLocalizationCommand request, CancellationToken cancellationToken)
    {
        try
        {
            await _validator.ValidateAndThrowAsync(request, cancellationToken);

            var dto = request.CreatePartnerSectionLocalizationDto;

            var section = await _repositoryWrapper.PartnerSectionsRepository
                .GetFirstOrDefaultAsync(new QueryOptions<PartnerSection>
                {
                    Filter = s => s.Id == dto.EntityId,
                    Include = q => q.Include(s => s.Partners)
                });

            if (section is null)
            {
                return Result.Fail<PartnerSectionLocalizationDto>(NotFoundErrors.NotFound(dto.EntityId, typeof(PartnerSection)));
            }

            await using var transaction = await _repositoryWrapper.BeginTransactionAsync(
                IsolationLevel.Serializable, cancellationToken);

            var sectionEntity = _mapper.Map<PartnerSectionLocalization>(dto);
            var createdSection = await _sectionLocalizationService.CreateEntityLocalizationAsync(sectionEntity);

            var partnersResult = await _partnersUpdater.UpsertPartnersAsync(section, dto.Partners, dto.LanguageId);
            if (partnersResult.IsFailed)
            {
                return Result.Fail<PartnerSectionLocalizationDto>(partnersResult.Errors);
            }

            await transaction.CommitAsync(cancellationToken);

            var response = _mapper.Map<PartnerSectionLocalizationDto>(createdSection) with
            {
                Partners = partnersResult.Value
            };

            return Result.Ok(response);
        }
        catch (KeyNotFoundException knfex)
        {
            return Result.Fail<PartnerSectionLocalizationDto>(new NotFoundError(knfex.Message));
        }
        catch (InvalidOperationException)
        {
            return Result.Fail<PartnerSectionLocalizationDto>(ErrorMessagesConstants.FailedToCreateEntity(typeof(PartnerSectionLocalization)));
        }
        catch (ValidationException vex)
        {
            return Result.Fail<PartnerSectionLocalizationDto>(vex.Errors.Select(e => (IError)new ValidationError(e.PropertyName, e.ErrorMessage)));
        }
        catch (DbUpdateException)
        {
            return Result.Fail<PartnerSectionLocalizationDto>(ErrorMessagesConstants.FailedToCreateEntityInDatabase(typeof(PartnerSectionLocalization)));
        }
    }
}

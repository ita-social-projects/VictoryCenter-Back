using AutoMapper;
using FluentResults;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using VictoryCenter.BLL.Constants;
using VictoryCenter.BLL.DTOs.Admin.ScientificPublications;
using VictoryCenter.BLL.Errors;
using VictoryCenter.DAL.Entities;
using VictoryCenter.DAL.Repositories.Interfaces.Base;
using VictoryCenter.DAL.Repositories.Options;

namespace VictoryCenter.BLL.Commands.Admin.ScientificPublications.UpdateStatus;

public class UpdateScientificPublicationStatusHandler
    : IRequestHandler<UpdateScientificPublicationStatusCommand, Result<ScientificPublicationDto>>
{
    private readonly IMapper _mapper;
    private readonly IRepositoryWrapper _repositoryWrapper;
    private readonly IValidator<UpdateScientificPublicationStatusCommand> _validator;
    private readonly TimeProvider _timeProvider;

    public UpdateScientificPublicationStatusHandler(
        IMapper mapper,
        IRepositoryWrapper repositoryWrapper,
        IValidator<UpdateScientificPublicationStatusCommand> validator,
        TimeProvider timeProvider)
    {
        _mapper = mapper;
        _repositoryWrapper = repositoryWrapper;
        _validator = validator;
        _timeProvider = timeProvider;
    }

    public async Task<Result<ScientificPublicationDto>> Handle(
        UpdateScientificPublicationStatusCommand request,
        CancellationToken cancellationToken)
    {
        try
        {
            await _validator.ValidateAndThrowAsync(request, cancellationToken);

            var entity = await _repositoryWrapper.ScientificPublicationsRepository.GetFirstOrDefaultAsync(
                new QueryOptions<ScientificPublication>
                {
                    Filter = x => x.Id == request.Id,
                    Include = e => e.Include(x => x.Localizations).ThenInclude(l => l.Language),
                    AsNoTracking = false
                });

            if (entity is null)
            {
                return Result.Fail<ScientificPublicationDto>(
                    NotFoundErrors.NotFound(request.Id, typeof(ScientificPublication)));
            }

            if (entity.Status != request.Status.Status)
            {
                entity.Status = request.Status.Status;
                entity.UpdatedAt = _timeProvider.GetUtcNow();

                if (await _repositoryWrapper.SaveChangesAsync() <= 0)
                {
                    return Result.Fail<ScientificPublicationDto>(
                        ErrorMessagesConstants.FailedToUpdateEntity(typeof(ScientificPublication)));
                }
            }

            return Result.Ok(_mapper.Map<ScientificPublicationDto>(entity));
        }
        catch (ValidationException ex)
        {
            return Result.Fail<ScientificPublicationDto>(
                ex.Errors.Select(e => (IError)new ValidationError(e.PropertyName, e.ErrorMessage)));
        }
        catch (DbUpdateException)
        {
            return Result.Fail<ScientificPublicationDto>(
                ErrorMessagesConstants.FailedToUpdateEntityInDatabase(typeof(ScientificPublication)));
        }
    }
}

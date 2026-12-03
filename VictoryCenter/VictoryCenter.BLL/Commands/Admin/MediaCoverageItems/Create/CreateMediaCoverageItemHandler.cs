using AutoMapper;
using FluentResults;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using VictoryCenter.BLL.Constants;
using VictoryCenter.BLL.DTOs.Admin.MediaCoverageItems;
using VictoryCenter.BLL.Errors;
using VictoryCenter.BLL.Helpers;
using VictoryCenter.BLL.Interfaces.ReorderService;
using VictoryCenter.DAL.Entities;
using VictoryCenter.DAL.Repositories.Interfaces.Base;

namespace VictoryCenter.BLL.Commands.Admin.MediaCoverageItems.Create;

public class CreateMediaCoverageItemHandler
    : IRequestHandler<CreateMediaCoverageItemCommand, Result<MediaCoverageItemDto>>
{
    private const int MaxSaveAttempts = 3;

    private readonly IMapper _mapper;
    private readonly IRepositoryWrapper _repositoryWrapper;
    private readonly IValidator<CreateMediaCoverageItemCommand> _validator;
    private readonly IReorderService _reorderService;
    private readonly TimeProvider _timeProvider;

    public CreateMediaCoverageItemHandler(
        IMapper mapper,
        IRepositoryWrapper repositoryWrapper,
        IValidator<CreateMediaCoverageItemCommand> validator,
        IReorderService reorderService,
        TimeProvider timeProvider)
    {
        _mapper = mapper;
        _repositoryWrapper = repositoryWrapper;
        _validator = validator;
        _reorderService = reorderService;
        _timeProvider = timeProvider;
    }

    public async Task<Result<MediaCoverageItemDto>> Handle(
        CreateMediaCoverageItemCommand request,
        CancellationToken cancellationToken)
    {
        try
        {
            await _validator.ValidateAndThrowAsync(request, cancellationToken);

            var imageResult = await ImageValidationHelper.ValidateAndGetImageAsync(
                _repositoryWrapper,
                request.CreateMediaCoverageItemDto.ImageId);

            if (imageResult.IsFailed)
            {
                return Result.Fail<MediaCoverageItemDto>(imageResult.Errors);
            }

            var now = _timeProvider.GetUtcNow();
            var entity = _mapper.Map<MediaCoverageItem>(request.CreateMediaCoverageItemDto);
            entity.Image = imageResult.Value!;
            entity.CreatedAt = now;
            entity.UpdatedAt = now;
            entity.Priority = await _reorderService.GetNextDisplayOrderAsync<MediaCoverageItem>();

            await _repositoryWrapper.MediaCoverageItemsRepository.CreateAsync(entity);

            if (await SaveWithPriorityRetryAsync(entity) <= 0)
            {
                return Result.Fail<MediaCoverageItemDto>(
                    ErrorMessagesConstants.FailedToCreateEntity(typeof(MediaCoverageItem)));
            }

            return Result.Ok(_mapper.Map<MediaCoverageItemDto>(entity));
        }
        catch (DbUpdateException)
        {
            return Result.Fail<MediaCoverageItemDto>(
                ErrorMessagesConstants.FailedToCreateEntityInDatabase(typeof(MediaCoverageItem)));
        }
        catch (ValidationException ex)
        {
            return Result.Fail<MediaCoverageItemDto>(
                ex.Errors.Select(e => (IError)new ValidationError(e.PropertyName, e.ErrorMessage)));
        }
    }

    // A concurrent create can take the same priority first; the unique index rejects ours, so take the next one.
    private async Task<int> SaveWithPriorityRetryAsync(MediaCoverageItem entity)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                return await _repositoryWrapper.SaveChangesAsync();
            }
            catch (DbUpdateException) when (attempt < MaxSaveAttempts)
            {
                var priority = entity.Priority;
                if (!await _repositoryWrapper.MediaCoverageItemsRepository.ExistsAsync(item => item.Priority == priority))
                {
                    throw;
                }

                entity.Priority = await _reorderService.GetNextDisplayOrderAsync<MediaCoverageItem>();
            }
        }
    }
}

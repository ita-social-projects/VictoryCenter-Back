using AutoMapper;
using FluentResults;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using VictoryCenter.BLL.Constants;
using VictoryCenter.BLL.DTOs.Admin.MediaCoverageItems;
using VictoryCenter.BLL.Errors;
using VictoryCenter.BLL.Helpers;
using VictoryCenter.DAL.Entities;
using VictoryCenter.DAL.Enums;
using VictoryCenter.DAL.Repositories.Interfaces.Base;
using VictoryCenter.DAL.Repositories.Options;

namespace VictoryCenter.BLL.Commands.Admin.MediaCoverageItems.Update;

/// <summary>
/// Replacing the image only changes the reference; the previous image is managed through the image API.
/// </summary>
public class UpdateMediaCoverageItemHandler
    : IRequestHandler<UpdateMediaCoverageItemCommand, Result<MediaCoverageItemDto>>
{
    private readonly IMapper _mapper;
    private readonly IRepositoryWrapper _repositoryWrapper;
    private readonly IValidator<UpdateMediaCoverageItemCommand> _validator;
    private readonly TimeProvider _timeProvider;

    public UpdateMediaCoverageItemHandler(
        IMapper mapper,
        IRepositoryWrapper repositoryWrapper,
        IValidator<UpdateMediaCoverageItemCommand> validator,
        TimeProvider timeProvider)
    {
        _mapper = mapper;
        _repositoryWrapper = repositoryWrapper;
        _validator = validator;
        _timeProvider = timeProvider;
    }

    public async Task<Result<MediaCoverageItemDto>> Handle(
        UpdateMediaCoverageItemCommand request,
        CancellationToken cancellationToken)
    {
        try
        {
            await _validator.ValidateAndThrowAsync(request, cancellationToken);

            var entity = await _repositoryWrapper.MediaCoverageItemsRepository
                .GetFirstOrDefaultAsync(new QueryOptions<MediaCoverageItem>
                {
                    Filter = x => x.Id == request.Id,
                    Include = e => e.Include(x => x.Localizations).ThenInclude(l => l.Language),
                    AsNoTracking = false
                });

            if (entity is null)
            {
                return Result.Fail<MediaCoverageItemDto>(
                    NotFoundErrors.NotFound(request.Id, typeof(MediaCoverageItem)));
            }

            var imageResult = await ImageValidationHelper.ValidateAndGetImageAsync(
                _repositoryWrapper,
                request.UpdateMediaCoverageItemDto.ImageId);

            if (imageResult.IsFailed)
            {
                return Result.Fail<MediaCoverageItemDto>(imageResult.Errors);
            }

            MarkTranslationsOutdatedIfSourceChanged(request.UpdateMediaCoverageItemDto, entity);

            _mapper.Map(request.UpdateMediaCoverageItemDto, entity);
            entity.Image = imageResult.Value!;
            entity.UpdatedAt = _timeProvider.GetUtcNow();

            _repositoryWrapper.MediaCoverageItemsRepository.Update(entity);

            if (await _repositoryWrapper.SaveChangesAsync() > 0)
            {
                return Result.Ok(_mapper.Map<MediaCoverageItemDto>(entity));
            }

            return Result.Fail<MediaCoverageItemDto>(
                ErrorMessagesConstants.FailedToUpdateEntity(typeof(MediaCoverageItem)));
        }
        catch (DbUpdateException)
        {
            return Result.Fail<MediaCoverageItemDto>(
                ErrorMessagesConstants.FailedToUpdateEntityInDatabase(typeof(MediaCoverageItem)));
        }
        catch (ValidationException ex)
        {
            return Result.Fail<MediaCoverageItemDto>(
                ex.Errors.Select(e => (IError)new ValidationError(e.PropertyName, e.ErrorMessage)));
        }
    }

    private static void MarkTranslationsOutdatedIfSourceChanged(UpdateMediaCoverageItemDto dto, MediaCoverageItem entity)
    {
        if (string.Equals(dto.AltText.Trim(), entity.AltText, StringComparison.Ordinal))
        {
            return;
        }

        foreach (var localization in entity.Localizations)
        {
            localization.TranslationStatus = TranslationStatus.Outdated;
        }
    }
}

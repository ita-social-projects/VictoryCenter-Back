using AutoMapper;
using FluentResults;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using VictoryCenter.BLL.Constants;
using VictoryCenter.BLL.DTOs.Admin.ScientificPublications;
using VictoryCenter.BLL.Errors;
using VictoryCenter.BLL.Exceptions.BlobStorageExceptions;
using VictoryCenter.BLL.Helpers;
using VictoryCenter.BLL.Interfaces.PdfStorage;
using VictoryCenter.DAL.Entities;
using VictoryCenter.DAL.Enums;
using VictoryCenter.DAL.Repositories.Interfaces.Base;
using VictoryCenter.DAL.Repositories.Options;

namespace VictoryCenter.BLL.Commands.Admin.ScientificPublications.Update;

public class UpdateScientificPublicationHandler
    : IRequestHandler<UpdateScientificPublicationCommand, Result<ScientificPublicationDto>>
{
    private readonly IMapper _mapper;
    private readonly IRepositoryWrapper _repositoryWrapper;
    private readonly IValidator<UpdateScientificPublicationCommand> _validator;
    private readonly IPdfService _pdfService;
    private readonly TimeProvider _timeProvider;

    public UpdateScientificPublicationHandler(
        IMapper mapper,
        IRepositoryWrapper repositoryWrapper,
        IValidator<UpdateScientificPublicationCommand> validator,
        IPdfService pdfService,
        TimeProvider timeProvider)
    {
        _mapper = mapper;
        _repositoryWrapper = repositoryWrapper;
        _validator = validator;
        _pdfService = pdfService;
        _timeProvider = timeProvider;
    }

    public async Task<Result<ScientificPublicationDto>> Handle(
        UpdateScientificPublicationCommand request,
        CancellationToken cancellationToken)
    {
        string? uploadedBlobName = null;
        var persisted = false;
        try
        {
            await _validator.ValidateAndThrowAsync(request, cancellationToken);

            var entity = await _repositoryWrapper.ScientificPublicationsRepository
                .GetFirstOrDefaultAsync(new QueryOptions<ScientificPublication>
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

            var dto = request.UpdateScientificPublicationDto;
            var keepsStoredPdf = entity.PdfBlobName is not null && !dto.RemovePdf;
            if (dto.File is null && !keepsStoredPdf && string.IsNullOrWhiteSpace(dto.ExternalUrl))
            {
                return Result.Fail<ScientificPublicationDto>(new ValidationError(
                    nameof(UpdateScientificPublicationCommand.UpdateScientificPublicationDto),
                    ScientificPublicationConstants.ResourceRequired));
            }

            MarkTranslationsOutdatedIfSourceChanged(dto, entity);

            _mapper.Map(dto, entity);
            uploadedBlobName = await ApplyPdfChangeAsync(dto, entity);
            entity.UpdatedAt = _timeProvider.GetUtcNow();

            if (await _repositoryWrapper.SaveChangesAsync() > 0)
            {
                persisted = true;
                return Result.Ok(_mapper.Map<ScientificPublicationDto>(entity));
            }

            return Result.Fail<ScientificPublicationDto>(
                ErrorMessagesConstants.FailedToUpdateEntity(typeof(ScientificPublication)));
        }
        catch (ValidationException ex)
        {
            return Result.Fail<ScientificPublicationDto>(
                ex.Errors.Select(e => (IError)new ValidationError(e.PropertyName, e.ErrorMessage)));
        }
        catch (InvalidPdfFormatException ex)
        {
            return Result.Fail<ScientificPublicationDto>(
                new ValidationError(nameof(UpdateScientificPublicationDto.File), ex.Message));
        }
        catch (BlobStorageException ex)
        {
            return Result.Fail<ScientificPublicationDto>(ErrorMessagesConstants.BlobStorageError(ex.Message));
        }
        catch (DbUpdateException)
        {
            return Result.Fail<ScientificPublicationDto>(
                ErrorMessagesConstants.FailedToUpdateEntityInDatabase(typeof(ScientificPublication)));
        }
        finally
        {
            if (uploadedBlobName is not null && !persisted)
            {
                _pdfService.DeletePdf(uploadedBlobName);
            }
        }
    }

    private async Task<string?> ApplyPdfChangeAsync(UpdateScientificPublicationDto dto, ScientificPublication entity)
    {
        if (dto.File is not null)
        {
            entity.PdfBlobName = await _pdfService.UploadPdfAsync(dto.File, Guid.NewGuid().ToString("N"));
            entity.PdfFileName = ScientificPublicationFileHelper.GetDisplayFileName(dto.File.FileName);
            entity.PdfFileSizeBytes = dto.File.Length;
            return entity.PdfBlobName;
        }

        if (dto.RemovePdf)
        {
            entity.PdfBlobName = null;
            entity.PdfFileName = null;
            entity.PdfFileSizeBytes = null;
        }

        return null;
    }

    private static void MarkTranslationsOutdatedIfSourceChanged(
        UpdateScientificPublicationDto dto,
        ScientificPublication entity)
    {
        if (string.Equals(dto.Title.Trim(), entity.Title, StringComparison.Ordinal)
            && string.Equals(dto.Description.Trim(), entity.Description, StringComparison.Ordinal))
        {
            return;
        }

        foreach (var localization in entity.Localizations)
        {
            localization.TranslationStatus = TranslationStatus.Outdated;
        }
    }
}

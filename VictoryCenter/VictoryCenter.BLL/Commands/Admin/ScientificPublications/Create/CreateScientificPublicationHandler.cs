using System.Data;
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
using VictoryCenter.BLL.Interfaces.ReorderService;
using VictoryCenter.DAL.Entities;
using VictoryCenter.DAL.Repositories.Interfaces.Base;

namespace VictoryCenter.BLL.Commands.Admin.ScientificPublications.Create;

public class CreateScientificPublicationHandler
    : IRequestHandler<CreateScientificPublicationCommand, Result<ScientificPublicationDto>>
{
    private readonly IMapper _mapper;
    private readonly IRepositoryWrapper _repositoryWrapper;
    private readonly IValidator<CreateScientificPublicationCommand> _validator;
    private readonly IReorderService _reorderService;
    private readonly IPdfService _pdfService;
    private readonly TimeProvider _timeProvider;

    public CreateScientificPublicationHandler(
        IMapper mapper,
        IRepositoryWrapper repositoryWrapper,
        IValidator<CreateScientificPublicationCommand> validator,
        IReorderService reorderService,
        IPdfService pdfService,
        TimeProvider timeProvider)
    {
        _mapper = mapper;
        _repositoryWrapper = repositoryWrapper;
        _validator = validator;
        _reorderService = reorderService;
        _pdfService = pdfService;
        _timeProvider = timeProvider;
    }

    public async Task<Result<ScientificPublicationDto>> Handle(
        CreateScientificPublicationCommand request,
        CancellationToken cancellationToken)
    {
        string? uploadedBlobName = null;
        var persisted = false;
        try
        {
            await _validator.ValidateAndThrowAsync(request, cancellationToken);

            var dto = request.CreateScientificPublicationDto;
            var now = _timeProvider.GetUtcNow();
            var entity = _mapper.Map<ScientificPublication>(dto);
            entity.CreatedAt = now;
            entity.UpdatedAt = now;

            if (dto.File is not null)
            {
                uploadedBlobName = await _pdfService.UploadPdfAsync(dto.File, Guid.NewGuid().ToString("N"));
                entity.PdfBlobName = uploadedBlobName;
                entity.PdfFileName = ScientificPublicationFileHelper.GetDisplayFileName(dto.File.FileName);
                entity.PdfFileSizeBytes = dto.File.Length;
            }

            await using var transaction = await _repositoryWrapper.BeginTransactionAsync(
                IsolationLevel.Serializable, cancellationToken);

            entity.Priority = await _reorderService.GetNextDisplayOrderAsync<ScientificPublication>();
            await _repositoryWrapper.ScientificPublicationsRepository.CreateAsync(entity);

            if (await _repositoryWrapper.SaveChangesAsync() <= 0)
            {
                return Result.Fail<ScientificPublicationDto>(
                    ErrorMessagesConstants.FailedToCreateEntity(typeof(ScientificPublication)));
            }

            await transaction.CommitAsync(cancellationToken);
            persisted = true;

            return Result.Ok(_mapper.Map<ScientificPublicationDto>(entity));
        }
        catch (ValidationException ex)
        {
            return Result.Fail<ScientificPublicationDto>(
                ex.Errors.Select(e => (IError)new ValidationError(e.PropertyName, e.ErrorMessage)));
        }
        catch (InvalidPdfFormatException ex)
        {
            return Result.Fail<ScientificPublicationDto>(
                new ValidationError(nameof(CreateScientificPublicationDto.File), ex.Message));
        }
        catch (BlobStorageException ex)
        {
            return Result.Fail<ScientificPublicationDto>(ErrorMessagesConstants.BlobStorageError(ex.Message));
        }
        catch (DbUpdateException)
        {
            return Result.Fail<ScientificPublicationDto>(
                ErrorMessagesConstants.FailedToCreateEntityInDatabase(typeof(ScientificPublication)));
        }
        finally
        {
            if (uploadedBlobName is not null && !persisted)
            {
                _pdfService.DeletePdf(uploadedBlobName);
            }
        }
    }
}

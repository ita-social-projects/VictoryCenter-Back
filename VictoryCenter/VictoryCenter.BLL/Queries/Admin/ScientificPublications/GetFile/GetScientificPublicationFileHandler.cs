using FluentResults;
using MediatR;
using VictoryCenter.BLL.Constants;
using VictoryCenter.BLL.DTOs.Admin.ScientificPublications;
using VictoryCenter.BLL.Errors;
using VictoryCenter.BLL.Exceptions.BlobStorageExceptions;
using VictoryCenter.BLL.Interfaces.PdfStorage;
using VictoryCenter.DAL.Entities;
using VictoryCenter.DAL.Enums;
using VictoryCenter.DAL.Repositories.Interfaces.Base;
using VictoryCenter.DAL.Repositories.Options;

namespace VictoryCenter.BLL.Queries.Admin.ScientificPublications.GetFile;

public class GetScientificPublicationFileHandler
    : IRequestHandler<GetScientificPublicationFileQuery, Result<ScientificPublicationFileDto>>
{
    private readonly IRepositoryWrapper _repositoryWrapper;
    private readonly IPdfService _pdfService;

    public GetScientificPublicationFileHandler(IRepositoryWrapper repositoryWrapper, IPdfService pdfService)
    {
        _repositoryWrapper = repositoryWrapper;
        _pdfService = pdfService;
    }

    public async Task<Result<ScientificPublicationFileDto>> Handle(
        GetScientificPublicationFileQuery request,
        CancellationToken cancellationToken)
    {
        var publication = await _repositoryWrapper.ScientificPublicationsRepository.GetFirstOrDefaultAsync(
            new QueryOptions<ScientificPublication>
            {
                Filter = item => item.Id == request.Id
                    && item.PdfBlobName != null
                    && (!request.PublishedOnly || item.Status == Status.Published),
                AsNoTracking = true
            });

        if (publication is null)
        {
            return Result.Fail<ScientificPublicationFileDto>(
                NotFoundErrors.NotFound(request.Id, typeof(ScientificPublication)));
        }

        try
        {
            var stream = await _pdfService.GetPdfAsync(publication.PdfBlobName!);
            return Result.Ok(new ScientificPublicationFileDto(stream, publication.PdfFileName ?? "document.pdf"));
        }
        catch (BlobNotFoundException)
        {
            return Result.Fail<ScientificPublicationFileDto>(
                NotFoundErrors.NotFound(request.Id, typeof(ScientificPublication)));
        }
        catch (BlobFileSystemException)
        {
            return Result.Fail<ScientificPublicationFileDto>(ErrorMessagesConstants.FailedToRetrievePdf());
        }
    }
}

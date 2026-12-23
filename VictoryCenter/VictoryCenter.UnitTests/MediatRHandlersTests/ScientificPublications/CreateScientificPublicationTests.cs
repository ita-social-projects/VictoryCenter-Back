using System.Data;
using System.Linq.Expressions;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Moq;
using VictoryCenter.BLL.Commands.Admin.ScientificPublications.Create;
using VictoryCenter.BLL.Constants;
using VictoryCenter.BLL.DTOs.Admin.ScientificPublications;
using VictoryCenter.BLL.Errors;
using VictoryCenter.BLL.Exceptions.BlobStorageExceptions;
using VictoryCenter.BLL.Interfaces.PdfStorage;
using VictoryCenter.BLL.Interfaces.ReorderService;
using VictoryCenter.DAL.Entities;
using VictoryCenter.DAL.Enums;
using VictoryCenter.DAL.Repositories.Interfaces.Base;

namespace VictoryCenter.UnitTests.MediatRHandlersTests.ScientificPublications;

public class CreateScientificPublicationTests
{
    private readonly Mock<IRepositoryWrapper> _repositoryWrapperMock = new();
    private readonly Mock<IValidator<CreateScientificPublicationCommand>> _validatorMock = new();
    private readonly Mock<IReorderService> _reorderServiceMock = new();
    private readonly Mock<IPdfService> _pdfServiceMock = new();
    private readonly Mock<IDbContextTransaction> _transactionMock = new();
    private readonly Mock<TimeProvider> _clockMock = ScientificPublicationTestData.CreateClock();
    private ScientificPublication? _created;

    public CreateScientificPublicationTests()
    {
        _validatorMock
            .Setup(v => v.ValidateAsync(It.IsAny<ValidationContext<CreateScientificPublicationCommand>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ValidationResult());
        _reorderServiceMock
            .Setup(r => r.GetNextDisplayOrderAsync<ScientificPublication>(It.IsAny<Expression<Func<ScientificPublication, bool>>?>()))
            .ReturnsAsync(4);
        _repositoryWrapperMock
            .Setup(r => r.BeginTransactionAsync(IsolationLevel.Serializable, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_transactionMock.Object);
        _repositoryWrapperMock
            .Setup(r => r.ScientificPublicationsRepository.CreateAsync(It.IsAny<ScientificPublication>()))
            .Callback<ScientificPublication>(entity => _created = entity)
            .ReturnsAsync((ScientificPublication entity) => entity);
        _repositoryWrapperMock.Setup(r => r.SaveChangesAsync()).ReturnsAsync(1);
    }

    [Fact]
    public async Task Handle_PdfAndUrl_ShouldUploadPdfAndStoreBothResources()
    {
        _pdfServiceMock
            .Setup(p => p.UploadPdfAsync(It.IsAny<IFormFile>(), It.IsAny<string?>()))
            .ReturnsAsync("generated.pdf");
        var file = ScientificPublicationTestData.PdfFile("My Paper.pdf", 321);
        var dto = Dto(file, "https://example.com/paper");

        var result = await Handler().Handle(new CreateScientificPublicationCommand(dto), CancellationToken.None);

        Assert.True(result.IsSuccess);
        var created = result.Value;
        Assert.Equal("generated.pdf", Captured().PdfBlobName);
        Assert.Equal("My Paper.pdf", created.PdfFileName);
        Assert.Equal(321, created.PdfFileSizeBytes);
        Assert.True(created.HasPdf);
        Assert.Equal("https://example.com/paper", created.ExternalUrl);
        Assert.Equal(4, created.Priority);
        Assert.Equal(ScientificPublicationTestData.Now, created.CreatedAt);
        Assert.Equal(ScientificPublicationTestData.Now, created.UpdatedAt);
        _transactionMock.Verify(t => t.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_UrlOnly_ShouldNotTouchPdfStorage()
    {
        var result = await Handler().Handle(
            new CreateScientificPublicationCommand(Dto(null, "https://example.com/paper")), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.False(result.Value.HasPdf);
        Assert.Null(Captured().PdfBlobName);
        _pdfServiceMock.Verify(p => p.UploadPdfAsync(It.IsAny<IFormFile>(), It.IsAny<string?>()), Times.Never);
    }

    [Fact]
    public async Task Handle_ValidationFails_ShouldReturnValidationErrorsAndNotUpload()
    {
        _validatorMock
            .Setup(v => v.ValidateAsync(It.IsAny<ValidationContext<CreateScientificPublicationCommand>>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new ValidationException([new ValidationFailure("ExternalUrl", "bad url")]));

        var result = await Handler().Handle(
            new CreateScientificPublicationCommand(Dto(ScientificPublicationTestData.PdfFile(), "javascript:alert(1)")),
            CancellationToken.None);

        Assert.True(result.IsFailed);
        var error = Assert.IsType<ValidationError>(Assert.Single(result.Errors));
        Assert.Equal("ExternalUrl", error.PropertyName);
        _pdfServiceMock.Verify(p => p.UploadPdfAsync(It.IsAny<IFormFile>(), It.IsAny<string?>()), Times.Never);
        _repositoryWrapperMock.Verify(r => r.SaveChangesAsync(), Times.Never);
    }

    [Fact]
    public async Task Handle_InvalidPdfContent_ShouldReturnValidationErrorOnFile()
    {
        _pdfServiceMock
            .Setup(p => p.UploadPdfAsync(It.IsAny<IFormFile>(), It.IsAny<string?>()))
            .ThrowsAsync(new InvalidPdfFormatException(PdfReportConstants.InvalidPdfSignature));

        var result = await Handler().Handle(
            new CreateScientificPublicationCommand(Dto(ScientificPublicationTestData.PdfFile(), null)), CancellationToken.None);

        Assert.True(result.IsFailed);
        var error = Assert.IsType<ValidationError>(Assert.Single(result.Errors));
        Assert.Equal("File", error.PropertyName);
        Assert.Equal(PdfReportConstants.InvalidPdfSignature, error.Message);
        _repositoryWrapperMock.Verify(r => r.SaveChangesAsync(), Times.Never);
    }

    [Fact]
    public async Task Handle_StorageFailure_ShouldReturnStorageError()
    {
        _pdfServiceMock
            .Setup(p => p.UploadPdfAsync(It.IsAny<IFormFile>(), It.IsAny<string?>()))
            .ThrowsAsync(new BlobFileSystemException("x.pdf", "disk error", new IOException()));

        var result = await Handler().Handle(
            new CreateScientificPublicationCommand(Dto(ScientificPublicationTestData.PdfFile(), null)), CancellationToken.None);

        Assert.True(result.IsFailed);
        Assert.Equal(ErrorMessagesConstants.BlobStorageError("disk error"), result.Errors[0].Message);
    }

    [Fact]
    public async Task Handle_DbUpdateException_ShouldReturnFailureWithoutCommitting()
    {
        _repositoryWrapperMock.Setup(r => r.SaveChangesAsync()).ThrowsAsync(new DbUpdateException());

        var result = await Handler().Handle(
            new CreateScientificPublicationCommand(Dto(null, "https://example.com")), CancellationToken.None);

        Assert.True(result.IsFailed);
        Assert.Equal(
            ErrorMessagesConstants.FailedToCreateEntityInDatabase(typeof(ScientificPublication)),
            result.Errors[0].Message);
        _transactionMock.Verify(t => t.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_SaveChangesReturnsZero_ShouldReturnFailure()
    {
        _repositoryWrapperMock.Setup(r => r.SaveChangesAsync()).ReturnsAsync(0);

        var result = await Handler().Handle(
            new CreateScientificPublicationCommand(Dto(null, "https://example.com")), CancellationToken.None);

        Assert.True(result.IsFailed);
        Assert.Equal(ErrorMessagesConstants.FailedToCreateEntity(typeof(ScientificPublication)), result.Errors[0].Message);
        _transactionMock.Verify(t => t.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_SaveFailsAfterUpload_ShouldDeleteUploadedPdf()
    {
        _pdfServiceMock
            .Setup(p => p.UploadPdfAsync(It.IsAny<IFormFile>(), It.IsAny<string?>()))
            .ReturnsAsync("uploaded.pdf");
        _repositoryWrapperMock.Setup(r => r.SaveChangesAsync()).ThrowsAsync(new DbUpdateException());

        var result = await Handler().Handle(
            new CreateScientificPublicationCommand(Dto(ScientificPublicationTestData.PdfFile(), null)), CancellationToken.None);

        Assert.True(result.IsFailed);
        _pdfServiceMock.Verify(p => p.DeletePdf("uploaded.pdf"), Times.Once);
    }

    [Fact]
    public async Task Handle_SaveChangesReturnsZeroAfterUpload_ShouldDeleteUploadedPdf()
    {
        _pdfServiceMock
            .Setup(p => p.UploadPdfAsync(It.IsAny<IFormFile>(), It.IsAny<string?>()))
            .ReturnsAsync("uploaded.pdf");
        _repositoryWrapperMock.Setup(r => r.SaveChangesAsync()).ReturnsAsync(0);

        var result = await Handler().Handle(
            new CreateScientificPublicationCommand(Dto(ScientificPublicationTestData.PdfFile(), null)), CancellationToken.None);

        Assert.True(result.IsFailed);
        _pdfServiceMock.Verify(p => p.DeletePdf("uploaded.pdf"), Times.Once);
    }

    [Fact]
    public async Task Handle_SuccessfulSave_ShouldNotDeleteUploadedPdf()
    {
        _pdfServiceMock
            .Setup(p => p.UploadPdfAsync(It.IsAny<IFormFile>(), It.IsAny<string?>()))
            .ReturnsAsync("uploaded.pdf");

        var result = await Handler().Handle(
            new CreateScientificPublicationCommand(Dto(ScientificPublicationTestData.PdfFile(), null)), CancellationToken.None);

        Assert.True(result.IsSuccess);
        _pdfServiceMock.Verify(p => p.DeletePdf(It.IsAny<string>()), Times.Never);
    }

    private static CreateScientificPublicationDto Dto(IFormFile? file, string? url) => new()
    {
        Title = "  Title ",
        Description = " Description ",
        ExternalUrl = url,
        Status = Status.Draft,
        File = file
    };

    private ScientificPublication Captured() => _created ?? throw new InvalidOperationException("Nothing was created.");

    private CreateScientificPublicationHandler Handler() => new(
        ScientificPublicationTestData.CreateMapper(),
        _repositoryWrapperMock.Object,
        _validatorMock.Object,
        _reorderServiceMock.Object,
        _pdfServiceMock.Object,
        _clockMock.Object);
}

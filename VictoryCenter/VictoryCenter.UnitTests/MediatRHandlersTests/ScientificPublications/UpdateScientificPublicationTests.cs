using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Moq;
using VictoryCenter.BLL.Commands.Admin.ScientificPublications.Update;
using VictoryCenter.BLL.Constants;
using VictoryCenter.BLL.DTOs.Admin.ScientificPublications;
using VictoryCenter.BLL.Errors;
using VictoryCenter.BLL.Exceptions.BlobStorageExceptions;
using VictoryCenter.BLL.Interfaces.PdfStorage;
using VictoryCenter.DAL.Entities;
using VictoryCenter.DAL.Entities.Localization;
using VictoryCenter.DAL.Enums;
using VictoryCenter.DAL.Repositories.Interfaces.Base;
using VictoryCenter.DAL.Repositories.Options;

namespace VictoryCenter.UnitTests.MediatRHandlersTests.ScientificPublications;

public class UpdateScientificPublicationTests
{
    private readonly Mock<IRepositoryWrapper> _repositoryWrapperMock = new();
    private readonly Mock<IValidator<UpdateScientificPublicationCommand>> _validatorMock = new();
    private readonly Mock<IPdfService> _pdfServiceMock = new();
    private readonly Mock<TimeProvider> _clockMock = ScientificPublicationTestData.CreateClock();

    public UpdateScientificPublicationTests()
    {
        _validatorMock
            .Setup(v => v.ValidateAsync(It.IsAny<ValidationContext<UpdateScientificPublicationCommand>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ValidationResult());
        _repositoryWrapperMock.Setup(r => r.SaveChangesAsync()).ReturnsAsync(1);
        _pdfServiceMock
            .Setup(p => p.UploadPdfAsync(It.IsAny<IFormFile>(), It.IsAny<string?>()))
            .ReturnsAsync("replacement.pdf");
    }

    [Fact]
    public async Task Handle_MissingPublication_ShouldReturnNotFound()
    {
        SetupEntity(null);

        var result = await Handler().Handle(new UpdateScientificPublicationCommand(Dto(), 5), CancellationToken.None);

        Assert.True(result.IsFailed);
        Assert.True(result.HasError<NotFoundError>());
        _repositoryWrapperMock.Verify(r => r.SaveChangesAsync(), Times.Never);
    }

    [Fact]
    public async Task Handle_NewFile_ShouldReplaceStoredPdfMetadata()
    {
        var entity = ScientificPublicationTestData.Publication(pdf: "old.pdf");
        SetupEntity(entity);
        var dto = Dto(file: ScientificPublicationTestData.PdfFile("fresh.pdf", 999));

        var result = await Handler().Handle(new UpdateScientificPublicationCommand(dto, 1), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal("replacement.pdf", entity.PdfBlobName);
        Assert.Equal("fresh.pdf", entity.PdfFileName);
        Assert.Equal(999, entity.PdfFileSizeBytes);
        Assert.Equal(ScientificPublicationTestData.Now, entity.UpdatedAt);
        _repositoryWrapperMock.Verify(r => r.SaveChangesAsync(), Times.Once);
    }

    [Fact]
    public async Task Handle_NoFile_ShouldKeepStoredPdf()
    {
        var entity = ScientificPublicationTestData.Publication(pdf: "keep.pdf");
        SetupEntity(entity);

        var result = await Handler().Handle(new UpdateScientificPublicationCommand(Dto(url: null), 1), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal("keep.pdf", entity.PdfBlobName);
        Assert.Equal("stored.pdf", entity.PdfFileName);
        _pdfServiceMock.Verify(p => p.UploadPdfAsync(It.IsAny<IFormFile>(), It.IsAny<string?>()), Times.Never);
    }

    [Fact]
    public async Task Handle_RemovePdfWithUrl_ShouldClearPdfMetadata()
    {
        var entity = ScientificPublicationTestData.Publication(pdf: "remove.pdf");
        SetupEntity(entity);

        var result = await Handler().Handle(
            new UpdateScientificPublicationCommand(Dto(removePdf: true), 1), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Null(entity.PdfBlobName);
        Assert.Null(entity.PdfFileName);
        Assert.Null(entity.PdfFileSizeBytes);
        Assert.False(result.Value.HasPdf);
    }

    [Fact]
    public async Task Handle_RemovePdfAndNoUrl_ShouldFailWithoutSaving()
    {
        SetupEntity(ScientificPublicationTestData.Publication(pdf: "only.pdf", url: null));

        var result = await Handler().Handle(
            new UpdateScientificPublicationCommand(Dto(url: null, removePdf: true), 1), CancellationToken.None);

        AssertResourceRequired(result);
    }

    [Fact]
    public async Task Handle_UrlOnlyPublicationLosingUrlWithoutFile_ShouldFailWithoutSaving()
    {
        SetupEntity(ScientificPublicationTestData.Publication(pdf: null));

        var result = await Handler().Handle(new UpdateScientificPublicationCommand(Dto(url: "  "), 1), CancellationToken.None);

        AssertResourceRequired(result);
    }

    [Fact]
    public async Task Handle_PdfOnlyPublicationWithoutUrlOrFile_ShouldStayValid()
    {
        var entity = ScientificPublicationTestData.Publication(pdf: "stay.pdf", url: null);
        SetupEntity(entity);

        var result = await Handler().Handle(new UpdateScientificPublicationCommand(Dto(url: null), 1), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal("stay.pdf", entity.PdfBlobName);
    }

    [Fact]
    public async Task Handle_TitleChanged_ShouldMarkTranslationsOutdated()
    {
        var entity = ScientificPublicationTestData.Publication();
        entity.Localizations = [Translation()];
        SetupEntity(entity);

        await Handler().Handle(new UpdateScientificPublicationCommand(Dto(title: "Changed"), 1), CancellationToken.None);

        Assert.All(entity.Localizations, l => Assert.Equal(TranslationStatus.Outdated, l.TranslationStatus));
    }

    [Fact]
    public async Task Handle_DescriptionChanged_ShouldMarkTranslationsOutdated()
    {
        var entity = ScientificPublicationTestData.Publication();
        entity.Localizations = [Translation()];
        SetupEntity(entity);

        await Handler().Handle(new UpdateScientificPublicationCommand(Dto(description: "Changed"), 1), CancellationToken.None);

        Assert.All(entity.Localizations, l => Assert.Equal(TranslationStatus.Outdated, l.TranslationStatus));
    }

    [Fact]
    public async Task Handle_TextUnchangedExceptWhitespace_ShouldKeepTranslationsRelevant()
    {
        var entity = ScientificPublicationTestData.Publication();
        entity.Localizations = [Translation()];
        SetupEntity(entity);

        await Handler().Handle(
            new UpdateScientificPublicationCommand(Dto(title: "  Title  ", description: " Description "), 1),
            CancellationToken.None);

        Assert.All(entity.Localizations, l => Assert.Equal(TranslationStatus.Relevant, l.TranslationStatus));
    }

    [Fact]
    public async Task Handle_InvalidPdfContent_ShouldReturnValidationErrorAndLeaveEntityPdfUntouched()
    {
        var entity = ScientificPublicationTestData.Publication(pdf: "intact.pdf");
        SetupEntity(entity);
        _pdfServiceMock
            .Setup(p => p.UploadPdfAsync(It.IsAny<IFormFile>(), It.IsAny<string?>()))
            .ThrowsAsync(new InvalidPdfFormatException(PdfReportConstants.InvalidPdfSignature));

        var result = await Handler().Handle(
            new UpdateScientificPublicationCommand(Dto(file: ScientificPublicationTestData.PdfFile()), 1), CancellationToken.None);

        Assert.True(result.IsFailed);
        Assert.IsType<ValidationError>(Assert.Single(result.Errors));
        Assert.Equal("intact.pdf", entity.PdfBlobName);
        _repositoryWrapperMock.Verify(r => r.SaveChangesAsync(), Times.Never);
    }

    [Fact]
    public async Task Handle_ValidationFails_ShouldReturnValidationErrors()
    {
        _validatorMock
            .Setup(v => v.ValidateAsync(It.IsAny<ValidationContext<UpdateScientificPublicationCommand>>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new ValidationException([new ValidationFailure("Title", "bad")]));

        var result = await Handler().Handle(new UpdateScientificPublicationCommand(Dto(), 1), CancellationToken.None);

        Assert.Equal("Title", Assert.IsType<ValidationError>(Assert.Single(result.Errors)).PropertyName);
    }

    [Fact]
    public async Task Handle_DbUpdateException_ShouldReturnFailure()
    {
        SetupEntity(ScientificPublicationTestData.Publication());
        _repositoryWrapperMock.Setup(r => r.SaveChangesAsync()).ThrowsAsync(new DbUpdateException());

        var result = await Handler().Handle(new UpdateScientificPublicationCommand(Dto(), 1), CancellationToken.None);

        Assert.Equal(
            ErrorMessagesConstants.FailedToUpdateEntityInDatabase(typeof(ScientificPublication)),
            result.Errors[0].Message);
    }

    [Fact]
    public async Task Handle_SaveChangesReturnsZero_ShouldReturnFailure()
    {
        SetupEntity(ScientificPublicationTestData.Publication());
        _repositoryWrapperMock.Setup(r => r.SaveChangesAsync()).ReturnsAsync(0);

        var result = await Handler().Handle(new UpdateScientificPublicationCommand(Dto(), 1), CancellationToken.None);

        Assert.Equal(ErrorMessagesConstants.FailedToUpdateEntity(typeof(ScientificPublication)), result.Errors[0].Message);
    }

    [Fact]
    public async Task Handle_SaveFailsAfterUpload_ShouldDeleteReplacementPdf()
    {
        SetupEntity(ScientificPublicationTestData.Publication(pdf: "old.pdf"));
        _repositoryWrapperMock.Setup(r => r.SaveChangesAsync()).ThrowsAsync(new DbUpdateException());
        var dto = Dto(file: ScientificPublicationTestData.PdfFile("fresh.pdf", 999));

        var result = await Handler().Handle(new UpdateScientificPublicationCommand(dto, 1), CancellationToken.None);

        Assert.True(result.IsFailed);
        _pdfServiceMock.Verify(p => p.DeletePdf("replacement.pdf"), Times.Once);
        _pdfServiceMock.Verify(p => p.DeletePdf("old.pdf"), Times.Never);
    }

    [Fact]
    public async Task Handle_SuccessfulSaveWithNewFile_ShouldNotDeleteReplacementPdf()
    {
        SetupEntity(ScientificPublicationTestData.Publication(pdf: "old.pdf"));
        var dto = Dto(file: ScientificPublicationTestData.PdfFile("fresh.pdf", 999));

        var result = await Handler().Handle(new UpdateScientificPublicationCommand(dto, 1), CancellationToken.None);

        Assert.True(result.IsSuccess);
        _pdfServiceMock.Verify(p => p.DeletePdf(It.IsAny<string>()), Times.Never);
    }

    private static ScientificPublicationLocalization Translation() => new()
    {
        EntityId = 1,
        LanguageId = 2,
        Title = "Title",
        Description = "Description",
        TranslationStatus = TranslationStatus.Relevant,
        Language = new LocalizationLanguage { Id = 2, Code = "en", Name = "English" }
    };

    private static UpdateScientificPublicationDto Dto(
        string title = "Title",
        string description = "Description",
        string? url = "https://example.com/paper",
        IFormFile? file = null,
        bool removePdf = false) => new()
    {
        Title = title,
        Description = description,
        ExternalUrl = url,
        File = file,
        RemovePdf = removePdf,
        Status = Status.Draft
    };

    private static void AssertResourceRequired(FluentResults.Result<ScientificPublicationDto> result)
    {
        Assert.True(result.IsFailed);
        Assert.Equal(ScientificPublicationConstants.ResourceRequired, Assert.Single(result.Errors).Message);
    }

    private void SetupEntity(ScientificPublication? entity)
    {
        _repositoryWrapperMock
            .Setup(r => r.ScientificPublicationsRepository.GetFirstOrDefaultAsync(It.IsAny<QueryOptions<ScientificPublication>>()))
            .ReturnsAsync(entity);
    }

    private UpdateScientificPublicationHandler Handler() => new(
        ScientificPublicationTestData.CreateMapper(),
        _repositoryWrapperMock.Object,
        _validatorMock.Object,
        _pdfServiceMock.Object,
        _clockMock.Object);
}

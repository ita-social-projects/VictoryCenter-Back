using System.Data;
using System.Linq.Expressions;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Moq;
using VictoryCenter.BLL.Commands.Admin.ScientificPublications.Delete;
using VictoryCenter.BLL.Commands.Admin.ScientificPublications.Reorder;
using VictoryCenter.BLL.Commands.Admin.ScientificPublications.UpdateStatus;
using VictoryCenter.BLL.Constants;
using VictoryCenter.BLL.DTOs.Admin.ScientificPublications;
using VictoryCenter.BLL.Errors;
using VictoryCenter.BLL.Exceptions.BlobStorageExceptions;
using VictoryCenter.BLL.Helpers;
using VictoryCenter.BLL.Interfaces.PdfStorage;
using VictoryCenter.BLL.Interfaces.ReorderService;
using VictoryCenter.BLL.Queries.Admin.ScientificPublications.GetFile;
using VictoryCenter.DAL.Entities;
using VictoryCenter.DAL.Enums;
using VictoryCenter.DAL.Repositories.Interfaces.Base;
using VictoryCenter.DAL.Repositories.Options;

namespace VictoryCenter.UnitTests.MediatRHandlersTests.ScientificPublications;

public class ScientificPublicationOtherHandlersTests
{
    private readonly Mock<IRepositoryWrapper> _repositoryWrapperMock = new();
    private readonly Mock<IReorderService> _reorderServiceMock = new();
    private readonly Mock<IPdfService> _pdfServiceMock = new();
    private readonly Mock<IDbContextTransaction> _transactionMock = new();

    public ScientificPublicationOtherHandlersTests()
    {
        _repositoryWrapperMock.Setup(r => r.SaveChangesAsync()).ReturnsAsync(1);
        _repositoryWrapperMock
            .Setup(r => r.BeginTransactionAsync(IsolationLevel.Serializable, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_transactionMock.Object);
    }

    [Fact]
    public async Task Delete_MissingPublication_ShouldReturnNotFound()
    {
        SetupEntity(null);

        var result = await new DeleteScientificPublicationHandler(_repositoryWrapperMock.Object, _reorderServiceMock.Object)
            .Handle(new DeleteScientificPublicationCommand(5), CancellationToken.None);

        Assert.Equal(ErrorMessagesConstants.NotFound(5, typeof(ScientificPublication)), result.Errors[0].Message);
    }

    [Fact]
    public async Task Delete_ExistingPublication_ShouldDeleteRenumberAndCommit()
    {
        var entity = ScientificPublicationTestData.Publication(id: 5, pdf: "file.pdf");
        SetupEntity(entity);

        var result = await new DeleteScientificPublicationHandler(_repositoryWrapperMock.Object, _reorderServiceMock.Object)
            .Handle(new DeleteScientificPublicationCommand(5), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(5, result.Value);
        _repositoryWrapperMock.Verify(r => r.ScientificPublicationsRepository.Delete(entity), Times.Once);
        _reorderServiceMock.Verify(
            r => r.RenumberPriorityAsync<ScientificPublication>(It.IsAny<Expression<Func<ScientificPublication, bool>>?>()),
            Times.Once);
        _transactionMock.Verify(t => t.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);

        _pdfServiceMock.Verify(p => p.DeletePdf(It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task Delete_SaveFails_ShouldNotRenumberOrCommit()
    {
        SetupEntity(ScientificPublicationTestData.Publication(id: 5));
        _repositoryWrapperMock.Setup(r => r.SaveChangesAsync()).ReturnsAsync(0);

        var result = await new DeleteScientificPublicationHandler(_repositoryWrapperMock.Object, _reorderServiceMock.Object)
            .Handle(new DeleteScientificPublicationCommand(5), CancellationToken.None);

        Assert.True(result.IsFailed);
        _transactionMock.Verify(t => t.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
        _reorderServiceMock.Verify(
            r => r.RenumberPriorityAsync<ScientificPublication>(It.IsAny<Expression<Func<ScientificPublication, bool>>?>()),
            Times.Never);
    }

    [Fact]
    public async Task Delete_DbUpdateException_ShouldReturnFailure()
    {
        SetupEntity(ScientificPublicationTestData.Publication(id: 5));
        _repositoryWrapperMock.Setup(r => r.SaveChangesAsync()).ThrowsAsync(new DbUpdateException());

        var result = await new DeleteScientificPublicationHandler(_repositoryWrapperMock.Object, _reorderServiceMock.Object)
            .Handle(new DeleteScientificPublicationCommand(5), CancellationToken.None);

        Assert.Equal(ErrorMessagesConstants.FailedToDeleteEntity(typeof(ScientificPublication)), result.Errors[0].Message);
    }

    [Fact]
    public async Task UpdateStatus_ShouldPublishAndTouchUpdatedAt()
    {
        var entity = ScientificPublicationTestData.Publication(status: Status.Draft);
        SetupEntity(entity);

        var result = await StatusHandler().Handle(StatusCommand(Status.Published), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(Status.Published, entity.Status);
        Assert.Equal(Status.Published, result.Value.Status);
        Assert.Equal(ScientificPublicationTestData.Now, entity.UpdatedAt);
    }

    [Fact]
    public async Task UpdateStatus_ShouldUnpublish()
    {
        var entity = ScientificPublicationTestData.Publication(status: Status.Published);
        SetupEntity(entity);

        var result = await StatusHandler().Handle(StatusCommand(Status.Draft), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(Status.Draft, entity.Status);
    }

    [Fact]
    public async Task UpdateStatus_SameStatus_ShouldNotSave()
    {
        var entity = ScientificPublicationTestData.Publication(status: Status.Published);
        SetupEntity(entity);

        var result = await StatusHandler().Handle(StatusCommand(Status.Published), CancellationToken.None);

        Assert.True(result.IsSuccess);
        _repositoryWrapperMock.Verify(r => r.SaveChangesAsync(), Times.Never);
    }

    [Fact]
    public async Task UpdateStatus_MissingPublication_ShouldReturnNotFound()
    {
        SetupEntity(null);

        var result = await StatusHandler().Handle(StatusCommand(Status.Published), CancellationToken.None);

        Assert.True(result.HasError<NotFoundError>());
    }

    [Fact]
    public async Task UpdateStatus_ValidationFails_ShouldReturnValidationErrors()
    {
        var validator = new Mock<IValidator<UpdateScientificPublicationStatusCommand>>();
        validator
            .Setup(v => v.ValidateAsync(It.IsAny<ValidationContext<UpdateScientificPublicationStatusCommand>>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new ValidationException([new ValidationFailure("Status", "bad")]));

        var result = await StatusHandler(validator.Object).Handle(StatusCommand(Status.Published), CancellationToken.None);

        Assert.Equal("Status", Assert.IsType<ValidationError>(Assert.Single(result.Errors)).PropertyName);
    }

    [Fact]
    public async Task Reorder_InvalidIds_ShouldReturnValidationErrorsWithoutReordering()
    {
        var validator = new Mock<IValidator<ReorderScientificPublicationsCommand>>();
        validator
            .Setup(v => v.ValidateAsync(It.IsAny<ValidationContext<ReorderScientificPublicationsCommand>>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new ValidationException([new ValidationFailure("OrderedIds", "bad")]));

        var result = await new ReorderScientificPublicationsHandler(validator.Object, _reorderServiceMock.Object).Handle(
            new ReorderScientificPublicationsCommand(new ReorderScientificPublicationsDto { OrderedIds = [1, 1] }),
            CancellationToken.None);

        Assert.True(result.IsFailed);
        _reorderServiceMock.Verify(
            r => r.SwapElementsAsync(It.IsAny<List<long>>(), It.IsAny<Expression<Func<ScientificPublication, long>>>(), It.IsAny<Expression<Func<ScientificPublication, bool>>?>()),
            Times.Never);
    }

    [Fact]
    public async Task Reorder_ValidIds_ShouldDelegateToReorderService()
    {
        var validator = new Mock<IValidator<ReorderScientificPublicationsCommand>>();
        validator
            .Setup(v => v.ValidateAsync(It.IsAny<ValidationContext<ReorderScientificPublicationsCommand>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ValidationResult());
        List<long> ids = [3, 1, 2];

        var result = await new ReorderScientificPublicationsHandler(validator.Object, _reorderServiceMock.Object).Handle(
            new ReorderScientificPublicationsCommand(new ReorderScientificPublicationsDto { OrderedIds = ids }),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        _reorderServiceMock.Verify(
            r => r.SwapElementsAsync(ids, It.IsAny<Expression<Func<ScientificPublication, long>>>(), It.IsAny<Expression<Func<ScientificPublication, bool>>?>()),
            Times.Once);
    }

    [Fact]
    public async Task GetFile_ExistingPdf_ShouldReturnStreamAndOriginalName()
    {
        SetupEntity(ScientificPublicationTestData.Publication(pdf: "blob.pdf"));
        _pdfServiceMock.Setup(p => p.GetPdfAsync("blob.pdf")).ReturnsAsync(new MemoryStream([1, 2, 3]));

        var result = await FileHandler().Handle(new GetScientificPublicationFileQuery(1), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal("stored.pdf", result.Value.FileName);
        Assert.Equal(3, result.Value.Content.Length);
    }

    [Fact]
    public async Task GetFile_NoMatchingPublication_ShouldReturnNotFound()
    {
        SetupEntity(null);

        var result = await FileHandler().Handle(new GetScientificPublicationFileQuery(1, PublishedOnly: true), CancellationToken.None);

        Assert.True(result.HasError<NotFoundError>());
        _pdfServiceMock.Verify(p => p.GetPdfAsync(It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task GetFile_PublishedOnly_ShouldFilterOutUnpublishedAndUrlOnlyRecords()
    {
        QueryOptions<ScientificPublication>? options = null;
        _repositoryWrapperMock
            .Setup(r => r.ScientificPublicationsRepository.GetFirstOrDefaultAsync(It.IsAny<QueryOptions<ScientificPublication>>()))
            .Callback<QueryOptions<ScientificPublication>>(o => options = o)
            .ReturnsAsync((ScientificPublication?)null);

        await FileHandler().Handle(new GetScientificPublicationFileQuery(1, PublishedOnly: true), CancellationToken.None);
        var filter = options!.Filter!.Compile();

        Assert.True(filter(ScientificPublicationTestData.Publication(pdf: "a.pdf", status: Status.Published)));
        Assert.False(filter(ScientificPublicationTestData.Publication(pdf: "a.pdf", status: Status.Draft)));
        Assert.False(filter(ScientificPublicationTestData.Publication(pdf: null, status: Status.Published)));
        Assert.False(filter(ScientificPublicationTestData.Publication(id: 2, pdf: "a.pdf", status: Status.Published)));
    }

    [Fact]
    public async Task GetFile_AdminScope_ShouldIncludeDrafts()
    {
        QueryOptions<ScientificPublication>? options = null;
        _repositoryWrapperMock
            .Setup(r => r.ScientificPublicationsRepository.GetFirstOrDefaultAsync(It.IsAny<QueryOptions<ScientificPublication>>()))
            .Callback<QueryOptions<ScientificPublication>>(o => options = o)
            .ReturnsAsync((ScientificPublication?)null);

        await FileHandler().Handle(new GetScientificPublicationFileQuery(1), CancellationToken.None);

        Assert.True(options!.Filter!.Compile()(ScientificPublicationTestData.Publication(pdf: "a.pdf", status: Status.Draft)));
    }

    [Fact]
    public async Task GetFile_FileMissingInStorage_ShouldReturnNotFound()
    {
        SetupEntity(ScientificPublicationTestData.Publication(pdf: "blob.pdf"));
        _pdfServiceMock.Setup(p => p.GetPdfAsync("blob.pdf")).ThrowsAsync(new BlobNotFoundException("blob.pdf", "missing"));

        var result = await FileHandler().Handle(new GetScientificPublicationFileQuery(1), CancellationToken.None);

        Assert.True(result.HasError<NotFoundError>());
    }

    [Fact]
    public async Task GetFile_StorageReadFailure_ShouldReturnRetrievalError()
    {
        SetupEntity(ScientificPublicationTestData.Publication(pdf: "blob.pdf"));
        _pdfServiceMock
            .Setup(p => p.GetPdfAsync("blob.pdf"))
            .ThrowsAsync(new BlobFileSystemException("blob.pdf", "io", new IOException()));

        var result = await FileHandler().Handle(new GetScientificPublicationFileQuery(1), CancellationToken.None);

        Assert.Equal(ErrorMessagesConstants.FailedToRetrievePdf(), result.Errors[0].Message);
    }

    [Theory]
    [InlineData("paper.pdf", "paper.pdf")]
    [InlineData("C:\\Users\\me\\paper.pdf", "paper.pdf")]
    [InlineData("../../etc/passwd.pdf", "passwd.pdf")]
    [InlineData("  spaced name.pdf  ", "spaced name.pdf")]
    [InlineData("bad\r\nname\t.pdf", "badname.pdf")]
    [InlineData("", "document.pdf")]
    [InlineData(null, "document.pdf")]
    [InlineData("   ", "document.pdf")]
    public void FileHelper_ShouldReturnSafeDisplayName(string? input, string expected)
    {
        Assert.Equal(expected, ScientificPublicationFileHelper.GetDisplayFileName(input));
    }

    [Fact]
    public void FileHelper_LongName_ShouldBeTruncatedKeepingExtension()
    {
        var name = new string('a', 400) + ".pdf";

        var result = ScientificPublicationFileHelper.GetDisplayFileName(name);

        Assert.Equal(ScientificPublicationConstants.PdfFileNameMaxLength, result.Length);
        Assert.EndsWith(".pdf", result, StringComparison.Ordinal);
    }

    [Fact]
    public void FileHelper_OverlongExtension_ShouldNotThrowAndShouldRespectMaxLength()
    {
        var name = "a." + new string('x', 260);

        var result = ScientificPublicationFileHelper.GetDisplayFileName(name);

        Assert.Equal(ScientificPublicationConstants.PdfFileNameMaxLength, result.Length);
    }

    private static UpdateScientificPublicationStatusCommand StatusCommand(Status status) =>
        new(1, new UpdateScientificPublicationStatusDto { Status = status });

    private UpdateScientificPublicationStatusHandler StatusHandler(IValidator<UpdateScientificPublicationStatusCommand>? validator = null)
    {
        if (validator is null)
        {
            var mock = new Mock<IValidator<UpdateScientificPublicationStatusCommand>>();
            mock.Setup(v => v.ValidateAsync(It.IsAny<ValidationContext<UpdateScientificPublicationStatusCommand>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ValidationResult());
            validator = mock.Object;
        }

        return new UpdateScientificPublicationStatusHandler(
            ScientificPublicationTestData.CreateMapper(),
            _repositoryWrapperMock.Object,
            validator,
            ScientificPublicationTestData.CreateClock().Object);
    }

    private GetScientificPublicationFileHandler FileHandler() => new(_repositoryWrapperMock.Object, _pdfServiceMock.Object);

    private void SetupEntity(ScientificPublication? entity)
    {
        _repositoryWrapperMock
            .Setup(r => r.ScientificPublicationsRepository.GetFirstOrDefaultAsync(It.IsAny<QueryOptions<ScientificPublication>>()))
            .ReturnsAsync(entity);
    }
}

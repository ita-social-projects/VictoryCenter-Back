using System.Linq.Expressions;
using AutoMapper;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.EntityFrameworkCore;
using Moq;
using VictoryCenter.BLL.Commands.Admin.MediaCoverageItems.Create;
using VictoryCenter.BLL.Constants;
using VictoryCenter.BLL.DTOs.Admin.MediaCoverageItems;
using VictoryCenter.BLL.Errors;
using VictoryCenter.BLL.Interfaces.ReorderService;
using VictoryCenter.DAL.Entities;
using VictoryCenter.DAL.Enums;
using VictoryCenter.DAL.Repositories.Interfaces.Base;
using VictoryCenter.DAL.Repositories.Options;

namespace VictoryCenter.UnitTests.MediatRHandlersTests.MediaCoverageItems;

public class CreateMediaCoverageItemTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);

    private readonly Mock<IMapper> _mapperMock = new();
    private readonly Mock<IRepositoryWrapper> _repositoryWrapperMock = new();
    private readonly Mock<IValidator<CreateMediaCoverageItemCommand>> _validatorMock = new();
    private readonly Mock<IReorderService> _reorderServiceMock = new();
    private readonly Mock<TimeProvider> _timeProviderMock = new();

    private readonly CreateMediaCoverageItemDto _createDto = new()
    {
        ImageId = 7,
        ExternalUrl = "https://example.com/article",
        AltText = "Outlet logo",
        Status = Status.Published
    };

    private readonly Image _image = new() { Id = 7, BlobName = "blob", MimeType = "image/png" };

    public CreateMediaCoverageItemTests()
    {
        _timeProviderMock.Setup(t => t.GetUtcNow()).Returns(Now);
        _validatorMock
            .Setup(v => v.ValidateAsync(It.IsAny<ValidationContext<CreateMediaCoverageItemCommand>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ValidationResult());
    }

    [Fact]
    public async Task Handle_ValidRequest_ShouldCreateItemWithImagePriorityAndTimestamps()
    {
        var entity = new MediaCoverageItem();
        var expectedDto = new MediaCoverageItemDto { Id = 1 };
        SetupImage(_image);
        _mapperMock.Setup(m => m.Map<MediaCoverageItem>(_createDto)).Returns(entity);
        _mapperMock.Setup(m => m.Map<MediaCoverageItemDto>(entity)).Returns(expectedDto);
        _reorderServiceMock
            .Setup(r => r.GetNextDisplayOrderAsync<MediaCoverageItem>(It.IsAny<Expression<Func<MediaCoverageItem, bool>>?>()))
            .ReturnsAsync(4);
        _repositoryWrapperMock.Setup(r => r.MediaCoverageItemsRepository.CreateAsync(entity)).ReturnsAsync(entity);
        _repositoryWrapperMock.Setup(r => r.SaveChangesAsync()).ReturnsAsync(1);

        var result = await CreateHandler().Handle(new CreateMediaCoverageItemCommand(_createDto), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Same(expectedDto, result.Value);
        Assert.Same(_image, entity.Image);
        Assert.Equal(4, entity.Priority);
        Assert.Equal(Now, entity.CreatedAt);
        Assert.Equal(Now, entity.UpdatedAt);
    }

    [Fact]
    public async Task Handle_ImageDoesNotExist_ShouldReturnNotFoundAndNotSave()
    {
        SetupImage(null);

        var result = await CreateHandler().Handle(new CreateMediaCoverageItemCommand(_createDto), CancellationToken.None);

        Assert.True(result.IsFailed);
        Assert.True(result.HasError<NotFoundError>());
        _repositoryWrapperMock.Verify(r => r.SaveChangesAsync(), Times.Never);
    }

    [Fact]
    public async Task Handle_ValidationFails_ShouldReturnValidationErrors()
    {
        _validatorMock
            .Setup(v => v.ValidateAsync(It.IsAny<ValidationContext<CreateMediaCoverageItemCommand>>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new ValidationException([new ValidationFailure("ExternalUrl", "bad url")]));

        var result = await CreateHandler().Handle(new CreateMediaCoverageItemCommand(_createDto), CancellationToken.None);

        Assert.True(result.IsFailed);
        var error = Assert.IsType<ValidationError>(Assert.Single(result.Errors));
        Assert.Equal("ExternalUrl", error.PropertyName);
    }

    [Fact]
    public async Task Handle_DbUpdateException_ShouldReturnFailure()
    {
        var entity = new MediaCoverageItem();
        SetupImage(_image);
        _mapperMock.Setup(m => m.Map<MediaCoverageItem>(_createDto)).Returns(entity);
        _repositoryWrapperMock.Setup(r => r.MediaCoverageItemsRepository.CreateAsync(entity)).ReturnsAsync(entity);
        _repositoryWrapperMock.Setup(r => r.SaveChangesAsync()).ThrowsAsync(new DbUpdateException());

        var result = await CreateHandler().Handle(new CreateMediaCoverageItemCommand(_createDto), CancellationToken.None);

        Assert.True(result.IsFailed);
        Assert.Equal(
            ErrorMessagesConstants.FailedToCreateEntityInDatabase(typeof(MediaCoverageItem)),
            result.Errors[0].Message);
        _repositoryWrapperMock.Verify(r => r.SaveChangesAsync(), Times.Once);
    }

    [Fact]
    public async Task Handle_PriorityTakenByConcurrentCreate_ShouldRetryWithNextPriority()
    {
        var entity = new MediaCoverageItem();
        SetupSuccessfulCreate(entity);
        _reorderServiceMock
            .SetupSequence(r => r.GetNextDisplayOrderAsync<MediaCoverageItem>(It.IsAny<Expression<Func<MediaCoverageItem, bool>>?>()))
            .ReturnsAsync(3)
            .ReturnsAsync(4);
        _repositoryWrapperMock
            .Setup(r => r.MediaCoverageItemsRepository.ExistsAsync(It.IsAny<Expression<Func<MediaCoverageItem, bool>>>()))
            .ReturnsAsync(true);
        _repositoryWrapperMock
            .SetupSequence(r => r.SaveChangesAsync())
            .ThrowsAsync(new DbUpdateException())
            .ReturnsAsync(1);

        var result = await CreateHandler().Handle(new CreateMediaCoverageItemCommand(_createDto), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(4, entity.Priority);
        _repositoryWrapperMock.Verify(r => r.SaveChangesAsync(), Times.Exactly(2));
    }

    [Fact]
    public async Task Handle_PriorityConflictPersists_ShouldStopAfterMaxAttempts()
    {
        var entity = new MediaCoverageItem();
        SetupSuccessfulCreate(entity);
        _repositoryWrapperMock
            .Setup(r => r.MediaCoverageItemsRepository.ExistsAsync(It.IsAny<Expression<Func<MediaCoverageItem, bool>>>()))
            .ReturnsAsync(true);
        _repositoryWrapperMock.Setup(r => r.SaveChangesAsync()).ThrowsAsync(new DbUpdateException());

        var result = await CreateHandler().Handle(new CreateMediaCoverageItemCommand(_createDto), CancellationToken.None);

        Assert.True(result.IsFailed);
        Assert.Equal(
            ErrorMessagesConstants.FailedToCreateEntityInDatabase(typeof(MediaCoverageItem)),
            result.Errors[0].Message);
        _repositoryWrapperMock.Verify(r => r.SaveChangesAsync(), Times.Exactly(3));
    }

    private void SetupSuccessfulCreate(MediaCoverageItem entity)
    {
        SetupImage(_image);
        _mapperMock.Setup(m => m.Map<MediaCoverageItem>(_createDto)).Returns(entity);
        _mapperMock.Setup(m => m.Map<MediaCoverageItemDto>(entity)).Returns(new MediaCoverageItemDto());
        _repositoryWrapperMock.Setup(r => r.MediaCoverageItemsRepository.CreateAsync(entity)).ReturnsAsync(entity);
    }

    private void SetupImage(Image? image)
    {
        _repositoryWrapperMock
            .Setup(r => r.ImageRepository.GetFirstOrDefaultAsync(It.IsAny<QueryOptions<Image>>()))
            .ReturnsAsync(image);
    }

    private CreateMediaCoverageItemHandler CreateHandler() => new(
        _mapperMock.Object,
        _repositoryWrapperMock.Object,
        _validatorMock.Object,
        _reorderServiceMock.Object,
        _timeProviderMock.Object);
}

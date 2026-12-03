using AutoMapper;
using FluentValidation;
using FluentValidation.Results;
using Moq;
using VictoryCenter.BLL.Commands.Admin.MediaCoverageItems.Update;
using VictoryCenter.BLL.DTOs.Admin.MediaCoverageItems;
using VictoryCenter.BLL.Errors;
using VictoryCenter.DAL.Entities;
using VictoryCenter.DAL.Entities.Localization;
using VictoryCenter.DAL.Enums;
using VictoryCenter.DAL.Repositories.Interfaces.Base;
using VictoryCenter.DAL.Repositories.Options;

namespace VictoryCenter.UnitTests.MediatRHandlersTests.MediaCoverageItems;

public class UpdateMediaCoverageItemTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 1, 12, 0, 0, TimeSpan.Zero);

    private readonly Mock<IMapper> _mapperMock = new();
    private readonly Mock<IRepositoryWrapper> _repositoryWrapperMock = new();
    private readonly Mock<IValidator<UpdateMediaCoverageItemCommand>> _validatorMock = new();
    private readonly Mock<TimeProvider> _timeProviderMock = new();

    private readonly Image _newImage = new() { Id = 9, BlobName = "new", MimeType = "image/webp" };

    public UpdateMediaCoverageItemTests()
    {
        _timeProviderMock.Setup(t => t.GetUtcNow()).Returns(Now);
        _validatorMock
            .Setup(v => v.ValidateAsync(It.IsAny<ValidationContext<UpdateMediaCoverageItemCommand>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ValidationResult());
        _mapperMock.Setup(m => m.Map<MediaCoverageItemDto>(It.IsAny<MediaCoverageItem>()))
            .Returns(new MediaCoverageItemDto());
        _repositoryWrapperMock.Setup(r => r.SaveChangesAsync()).ReturnsAsync(1);
    }

    [Fact]
    public async Task Handle_ItemNotFound_ShouldReturnNotFound()
    {
        SetupEntity(null);

        var result = await CreateHandler().Handle(
            new UpdateMediaCoverageItemCommand(CreateDto("Alt"), 42),
            CancellationToken.None);

        Assert.True(result.IsFailed);
        Assert.True(result.HasError<NotFoundError>());
    }

    [Fact]
    public async Task Handle_ReplacementImageNotFound_ShouldFailWithoutSaving()
    {
        SetupEntity(CreateEntity("Alt"));
        SetupImage(null);

        var result = await CreateHandler().Handle(
            new UpdateMediaCoverageItemCommand(CreateDto("Alt"), 1),
            CancellationToken.None);

        Assert.True(result.IsFailed);
        Assert.True(result.HasError<NotFoundError>());
        _repositoryWrapperMock.Verify(r => r.SaveChangesAsync(), Times.Never);
    }

    [Fact]
    public async Task Handle_AltTextChanged_ShouldMarkTranslationsOutdatedAndReplaceImage()
    {
        var entity = CreateEntity("Old alt");
        SetupEntity(entity);
        SetupImage(_newImage);

        var result = await CreateHandler().Handle(
            new UpdateMediaCoverageItemCommand(CreateDto("New alt"), 1),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.All(entity.Localizations, l => Assert.Equal(TranslationStatus.Outdated, l.TranslationStatus));
        Assert.Same(_newImage, entity.Image);
        Assert.Equal(Now, entity.UpdatedAt);
    }

    [Fact]
    public async Task Handle_AltTextUnchanged_ShouldKeepTranslationsRelevant()
    {
        var entity = CreateEntity("Same alt");
        SetupEntity(entity);
        SetupImage(_newImage);

        var result = await CreateHandler().Handle(
            new UpdateMediaCoverageItemCommand(CreateDto("  Same alt  "), 1),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.All(entity.Localizations, l => Assert.Equal(TranslationStatus.Relevant, l.TranslationStatus));
    }

    private static UpdateMediaCoverageItemDto CreateDto(string altText) => new()
    {
        ImageId = 9,
        ExternalUrl = "https://example.com/new",
        AltText = altText,
        Status = Status.Published
    };

    private static MediaCoverageItem CreateEntity(string altText) => new()
    {
        Id = 1,
        ImageId = 3,
        ExternalUrl = "https://example.com/old",
        AltText = altText,
        Status = Status.Draft,
        Localizations =
        [
            new MediaCoverageItemLocalization { EntityId = 1, LanguageId = 2, AltText = "en", TranslationStatus = TranslationStatus.Relevant }
        ]
    };

    private void SetupEntity(MediaCoverageItem? entity)
    {
        _repositoryWrapperMock
            .Setup(r => r.MediaCoverageItemsRepository.GetFirstOrDefaultAsync(It.IsAny<QueryOptions<MediaCoverageItem>>()))
            .ReturnsAsync(entity);
    }

    private void SetupImage(Image? image)
    {
        _repositoryWrapperMock
            .Setup(r => r.ImageRepository.GetFirstOrDefaultAsync(It.IsAny<QueryOptions<Image>>()))
            .ReturnsAsync(image);
    }

    private UpdateMediaCoverageItemHandler CreateHandler() => new(
        _mapperMock.Object,
        _repositoryWrapperMock.Object,
        _validatorMock.Object,
        _timeProviderMock.Object);
}

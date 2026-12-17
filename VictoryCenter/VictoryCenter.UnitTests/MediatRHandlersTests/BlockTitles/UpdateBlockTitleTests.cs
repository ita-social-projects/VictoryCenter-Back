using AutoMapper;
using FluentResults;
using Microsoft.EntityFrameworkCore;
using Moq;
using VictoryCenter.BLL.Commands.Admin.BlockTitles.Update;
using VictoryCenter.BLL.Constants;
using VictoryCenter.BLL.DTOs.Admin.BlockTitles;
using VictoryCenter.BLL.Errors;
using VictoryCenter.DAL.Data;
using VictoryCenter.DAL.Entities;
using VictoryCenter.DAL.Entities.Localization;
using VictoryCenter.DAL.Enums;
using VictoryCenter.DAL.Repositories.Interfaces.Base;
using VictoryCenter.DAL.Repositories.Options;
using VictoryCenter.DAL.Repositories.Realizations.Base;
using VictoryCenter.UnitTests.Utils;

namespace VictoryCenter.UnitTests.MediatRHandlersTests.BlockTitles;

public class UpdateBlockTitleTests
{
    private const long EnglishLanguageId = 2;

    private readonly Mock<IMapper> _mapperMock = new();
    private readonly Mock<IRepositoryWrapper> _repositoryWrapperMock = new();

    public UpdateBlockTitleTests()
    {
        _mapperMock.Setup(mapper => mapper.Map<BlockTitleDto>(It.IsAny<BlockTitle>())).Returns(new BlockTitleDto());
        _repositoryWrapperMock.Setup(wrapper => wrapper.SaveChangesAsync()).ReturnsAsync(1);
        SetupLanguages(new LocalizationLanguage { Id = EnglishLanguageId, Code = "en", Name = "English" });
    }

    [Fact]
    public async Task Handle_UnknownLanguage_ShouldReturnNotFoundWithoutChangingTitle()
    {
        var entity = SetupSavedTitle();
        SetupLanguages();

        var result = await HandleAsync("New", "New English");

        Assert.True(result.HasError<NotFoundError>());
        Assert.Equal("Old", entity.Title);
        _repositoryWrapperMock.Verify(wrapper => wrapper.SaveChangesAsync(), Times.Never);
    }

    [Fact]
    public async Task Handle_LanguageDeletedBeforeSave_ShouldReturnNotFound()
    {
        var entity = SetupSavedTitle();
        entity.Localizations.Clear();
        _repositoryWrapperMock.Setup(wrapper => wrapper.SaveChangesAsync())
            .ThrowsAsync(SqlExceptionFactory.CreateDbUpdateException(547, "Foreign key constraint violation"));

        var result = await HandleAsync("New", "New English");

        var error = Assert.IsType<NotFoundError>(Assert.Single(result.Errors));
        Assert.Equal(
            ErrorMessagesConstants.NotFound([EnglishLanguageId], typeof(LocalizationLanguage)),
            error.Message);
    }

    [Fact]
    public async Task Handle_BothTitles_ShouldTrimAndKeepTranslationRelevant()
    {
        var entity = SetupSavedTitle();

        var result = await HandleAsync("  New  ", "  New English  ");

        Assert.True(result.IsSuccess);
        Assert.Equal("New", entity.Title);
        var localization = Assert.Single(entity.Localizations);
        Assert.Equal("New English", localization.Title);
        Assert.Equal(TranslationStatus.Relevant, localization.TranslationStatus);
    }

    [Theory]
    [InlineData("New", TranslationStatus.Outdated)]
    [InlineData(" Old ", TranslationStatus.Relevant)]
    public async Task Handle_TranslationOmitted_ShouldMarkItOutdatedOnlyWhenSourceChanged(
        string title,
        TranslationStatus expectedStatus)
    {
        var entity = SetupSavedTitle();

        var result = await HandleAsync(title);

        Assert.True(result.IsSuccess);
        var localization = Assert.Single(entity.Localizations);
        Assert.Equal("Old English", localization.Title);
        Assert.Equal(expectedStatus, localization.TranslationStatus);
    }

    [Theory]
    [InlineData("New", TranslationStatus.Relevant, TranslationStatus.Outdated)]
    [InlineData("Old", TranslationStatus.Relevant, TranslationStatus.Relevant)]
    [InlineData("Old", TranslationStatus.Outdated, TranslationStatus.Outdated)]
    public async Task Handle_SameTranslationResent_ShouldNotMarkItRelevant(
        string title,
        TranslationStatus savedStatus,
        TranslationStatus expectedStatus)
    {
        var entity = SetupSavedTitle();
        Assert.Single(entity.Localizations).TranslationStatus = savedStatus;

        var result = await HandleAsync(title, " Old English ");

        Assert.True(result.IsSuccess);
        var localization = Assert.Single(entity.Localizations);
        Assert.Equal("Old English", localization.Title);
        Assert.Equal(expectedStatus, localization.TranslationStatus);
    }

    [Fact]
    public async Task Handle_OutdatedTranslationChanged_ShouldMarkItRelevant()
    {
        var entity = SetupSavedTitle();
        Assert.Single(entity.Localizations).TranslationStatus = TranslationStatus.Outdated;

        var result = await HandleAsync("Old", "New English");

        Assert.True(result.IsSuccess);
        Assert.Equal(TranslationStatus.Relevant, Assert.Single(entity.Localizations).TranslationStatus);
    }

    [Fact]
    public async Task Handle_NothingChanged_ShouldSucceed()
    {
        SetupSavedTitle();
        _repositoryWrapperMock.Setup(wrapper => wrapper.SaveChangesAsync()).ReturnsAsync(0);

        var result = await HandleAsync("Old", "Old English");

        Assert.True(result.IsSuccess);
    }

    [Theory]
    [InlineData("New", null)]
    [InlineData("Old", "New English")]
    public async Task Handle_TitleOrTranslationChanged_ShouldChangeVersion(string title, string? englishTitle)
    {
        var entity = SetupSavedTitle();
        var loadedVersion = Guid.NewGuid();
        entity.Version = loadedVersion;

        var result = await HandleAsync(title, englishTitle);

        Assert.True(result.IsSuccess);
        Assert.NotEqual(loadedVersion, entity.Version);
        Assert.NotEqual(Guid.Empty, entity.Version);
    }

    [Fact]
    public async Task Handle_ConcurrentChange_ShouldReturnConflict()
    {
        var options = new DbContextOptionsBuilder<VictoryCenterDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var winningContext = new VictoryCenterDbContext(options);
        await using var losingContext = new VictoryCenterDbContext(options);
        winningContext.BlockTitles.Add(new BlockTitle
        {
            Key = BlockTitleConstants.PublicationsReviewsKey,
            Title = "Old"
        });
        await winningContext.SaveChangesAsync();
        await losingContext.BlockTitles.SingleAsync();

        var winner = await HandleAsync("Winner", repositoryWrapper: new RepositoryWrapper(winningContext));
        var loser = await HandleAsync("Loser", repositoryWrapper: new RepositoryWrapper(losingContext));

        Assert.True(winner.IsSuccess);
        Assert.True(loser.HasError<ConcurrencyConflictError>());
        await using var verificationContext = new VictoryCenterDbContext(options);
        Assert.Equal("Winner", (await verificationContext.BlockTitles.SingleAsync()).Title);
    }

    private Task<Result<BlockTitleDto>> HandleAsync(
        string title,
        string? englishTitle = null,
        IRepositoryWrapper? repositoryWrapper = null)
    {
        var dto = new UpdateBlockTitleDto
        {
            Title = title,
            Localizations = englishTitle is null
                ? []
                : [new UpdateBlockTitleLocalizationDto { LanguageId = EnglishLanguageId, Title = englishTitle }]
        };

        return new UpdateBlockTitleHandler(
                _mapperMock.Object,
                repositoryWrapper ?? _repositoryWrapperMock.Object,
                TimeProvider.System)
            .Handle(
                new UpdateBlockTitleCommand(BlockTitleConstants.PublicationsReviewsKey, dto),
                CancellationToken.None);
    }

    private BlockTitle SetupSavedTitle()
    {
        var entity = new BlockTitle
        {
            Id = 1,
            Key = BlockTitleConstants.PublicationsReviewsKey,
            Title = "Old",
            Localizations =
            [
                new BlockTitleLocalization { EntityId = 1, LanguageId = EnglishLanguageId, Title = "Old English" },
            ]
        };
        _repositoryWrapperMock
            .Setup(wrapper => wrapper.BlockTitlesRepository.GetFirstOrDefaultAsync(
                It.IsAny<QueryOptions<BlockTitle>>()))
            .ReturnsAsync(entity);
        return entity;
    }

    private void SetupLanguages(params LocalizationLanguage[] languages) =>
        _repositoryWrapperMock
            .Setup(wrapper => wrapper.LocalizationLanguagesRepository.GetAllAsync(
                It.IsAny<QueryOptions<LocalizationLanguage>>()))
            .ReturnsAsync(languages);
}

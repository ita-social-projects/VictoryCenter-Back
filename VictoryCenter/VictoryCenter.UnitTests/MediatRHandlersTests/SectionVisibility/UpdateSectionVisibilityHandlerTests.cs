using Microsoft.EntityFrameworkCore;
using Moq;
using VictoryCenter.BLL.Commands.Admin.SectionVisibility.Update;
using VictoryCenter.BLL.DTOs.Common.SectionVisibility;
using VictoryCenter.BLL.Errors;
using VictoryCenter.DAL.Enums;
using VictoryCenter.DAL.Repositories.Interfaces.Base;
using VictoryCenter.DAL.Repositories.Options;
using VictoryCenter.UnitTests.Utils;
using SectionVisibilityEntity = VictoryCenter.DAL.Entities.SectionVisibility;

namespace VictoryCenter.UnitTests.MediatRHandlersTests.SectionVisibility;

public class UpdateSectionVisibilityHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 4, 12, 0, 0, TimeSpan.Zero);

    private readonly Mock<IRepositoryWrapper> _repositoryWrapperMock = new();
    private readonly Mock<TimeProvider> _timeProviderMock = new();

    public UpdateSectionVisibilityHandlerTests()
    {
        _timeProviderMock.Setup(t => t.GetUtcNow()).Returns(Now);
    }

    [Fact]
    public async Task Handle_WhenSectionHasNoRow_CreatesHiddenRow()
    {
        SetUpExisting(null);
        SectionVisibilityEntity? created = null;
        _repositoryWrapperMock
            .Setup(r => r.SectionVisibilitiesRepository.CreateAsync(It.IsAny<SectionVisibilityEntity>()))
            .Callback<SectionVisibilityEntity>(entity => created = entity)
            .ReturnsAsync((SectionVisibilityEntity entity) => entity);

        var result = await CreateHandler().Handle(Command(PublicSection.History, true), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(PublicSection.History, result.Value.Section);
        Assert.True(result.Value.IsHidden);
        Assert.NotNull(created);
        Assert.Equal(PublicSection.History, created.Section);
        Assert.True(created.IsHidden);
        Assert.Equal(Now, created.CreatedAt);
        _repositoryWrapperMock.Verify(r => r.SaveChangesAsync(), Times.Once);
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public async Task Handle_WhenRowExists_SetsRequestedValue(bool stored, bool requested)
    {
        var entity = new SectionVisibilityEntity { Section = PublicSection.EventsAndNews, IsHidden = stored };
        SetUpExisting(entity);

        var result = await CreateHandler().Handle(Command(PublicSection.EventsAndNews, requested), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(requested, result.Value.IsHidden);
        Assert.Equal(requested, entity.IsHidden);
        _repositoryWrapperMock.Verify(
            r => r.SectionVisibilitiesRepository.CreateAsync(It.IsAny<SectionVisibilityEntity>()),
            Times.Never);
        _repositoryWrapperMock.Verify(r => r.SaveChangesAsync(), Times.Once);
    }

    [Fact]
    public async Task Handle_WhenUniqueConstraintViolated_ReturnsConcurrencyConflict()
    {
        SetUpExisting(null);
        _repositoryWrapperMock
            .Setup(r => r.SectionVisibilitiesRepository.CreateAsync(It.IsAny<SectionVisibilityEntity>()))
            .ReturnsAsync((SectionVisibilityEntity entity) => entity);
        _repositoryWrapperMock
            .Setup(r => r.SaveChangesAsync())
            .ThrowsAsync(SqlExceptionFactory.CreateDbUpdateException(2601, "Unique constraint violation"));

        var result = await CreateHandler().Handle(Command(PublicSection.History, true), CancellationToken.None);

        Assert.True(result.IsFailed);
        Assert.True(result.HasError<ConcurrencyConflictError>());
    }

    [Fact]
    public async Task Handle_WhenOtherDatabaseErrorOccurs_PropagatesException()
    {
        SetUpExisting(null);
        _repositoryWrapperMock
            .Setup(r => r.SectionVisibilitiesRepository.CreateAsync(It.IsAny<SectionVisibilityEntity>()))
            .ReturnsAsync((SectionVisibilityEntity entity) => entity);
        _repositoryWrapperMock.Setup(r => r.SaveChangesAsync()).ThrowsAsync(new DbUpdateException());

        await Assert.ThrowsAsync<DbUpdateException>(
            () => CreateHandler().Handle(Command(PublicSection.History, true), CancellationToken.None));
    }

    private static UpdateSectionVisibilityCommand Command(PublicSection section, bool isHidden)
        => new(section, new UpdateSectionVisibilityDto { IsHidden = isHidden });

    private void SetUpExisting(SectionVisibilityEntity? entity)
        => _repositoryWrapperMock
            .Setup(r => r.SectionVisibilitiesRepository.GetFirstOrDefaultAsync(It.IsAny<QueryOptions<SectionVisibilityEntity>>()))
            .ReturnsAsync(entity);

    private UpdateSectionVisibilityHandler CreateHandler() => new(_repositoryWrapperMock.Object, _timeProviderMock.Object);
}

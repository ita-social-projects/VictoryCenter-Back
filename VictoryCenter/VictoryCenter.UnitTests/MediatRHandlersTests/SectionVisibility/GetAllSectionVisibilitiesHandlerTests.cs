using Moq;
using VictoryCenter.BLL.Queries.Public.SectionVisibility.GetAll;
using VictoryCenter.DAL.Enums;
using VictoryCenter.DAL.Repositories.Interfaces.Base;
using VictoryCenter.DAL.Repositories.Options;
using SectionVisibilityEntity = VictoryCenter.DAL.Entities.SectionVisibility;

namespace VictoryCenter.UnitTests.MediatRHandlersTests.SectionVisibility;

public class GetAllSectionVisibilitiesHandlerTests
{
    private readonly Mock<IRepositoryWrapper> _repositoryWrapperMock = new();

    [Fact]
    public async Task Handle_WhenNothingStored_ReturnsEverySectionAsVisible()
    {
        SetUpStored([]);

        var result = await CreateHandler().Handle(new GetAllSectionVisibilitiesQuery(), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(Enum.GetValues<PublicSection>(), result.Value.Select(v => v.Section));
        Assert.All(result.Value, v => Assert.False(v.IsHidden));
    }

    [Fact]
    public async Task Handle_ReturnsStoredVisibilityPerSection()
    {
        SetUpStored(
        [
            new() { Section = PublicSection.History, IsHidden = true },
            new() { Section = PublicSection.EventsAndNews, IsHidden = false },
        ]);

        var result = await CreateHandler().Handle(new GetAllSectionVisibilitiesQuery(), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.True(result.Value.Single(v => v.Section == PublicSection.History).IsHidden);
        Assert.False(result.Value.Single(v => v.Section == PublicSection.EventsAndNews).IsHidden);
    }

    private void SetUpStored(List<SectionVisibilityEntity> stored)
        => _repositoryWrapperMock
            .Setup(r => r.SectionVisibilitiesRepository.GetAllAsync(It.IsAny<QueryOptions<SectionVisibilityEntity>>()))
            .ReturnsAsync(stored);

    private GetAllSectionVisibilitiesHandler CreateHandler() => new(_repositoryWrapperMock.Object);
}

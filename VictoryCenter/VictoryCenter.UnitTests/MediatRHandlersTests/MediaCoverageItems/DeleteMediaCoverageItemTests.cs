using System.Linq.Expressions;
using System.Transactions;
using Moq;
using VictoryCenter.BLL.Commands.Admin.MediaCoverageItems.Delete;
using VictoryCenter.BLL.Constants;
using VictoryCenter.BLL.Interfaces.ReorderService;
using VictoryCenter.DAL.Entities;
using VictoryCenter.DAL.Repositories.Interfaces.Base;
using VictoryCenter.DAL.Repositories.Options;

namespace VictoryCenter.UnitTests.MediatRHandlersTests.MediaCoverageItems;

public class DeleteMediaCoverageItemTests
{
    private readonly Mock<IRepositoryWrapper> _repositoryWrapperMock = new();
    private readonly Mock<IReorderService> _reorderServiceMock = new();

    [Fact]
    public async Task Handle_ItemNotFound_ShouldReturnNotFound()
    {
        Setup(null);

        var result = await CreateHandler().Handle(new DeleteMediaCoverageItemCommand(5), CancellationToken.None);

        Assert.True(result.IsFailed);
        Assert.Equal(ErrorMessagesConstants.NotFound(5, typeof(MediaCoverageItem)), result.Errors[0].Message);
    }

    [Fact]
    public async Task Handle_ItemExists_ShouldDeleteRenumberAndKeepImage()
    {
        var entity = new MediaCoverageItem { Id = 5, ImageId = 3 };
        Setup(entity);

        var result = await CreateHandler().Handle(new DeleteMediaCoverageItemCommand(5), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(5, result.Value);
        _repositoryWrapperMock.Verify(r => r.MediaCoverageItemsRepository.Delete(entity), Times.Once);
        _repositoryWrapperMock.Verify(r => r.ImageRepository.Delete(It.IsAny<Image>()), Times.Never);
        _reorderServiceMock.Verify(
            r => r.RenumberPriorityAsync<MediaCoverageItem>(It.IsAny<Expression<Func<MediaCoverageItem, bool>>?>()),
            Times.Once);
    }

    [Fact]
    public async Task Handle_SaveChangesReturnsZero_ShouldReturnFailureWithoutRenumbering()
    {
        Setup(new MediaCoverageItem { Id = 5 }, saveResult: 0);

        var result = await CreateHandler().Handle(new DeleteMediaCoverageItemCommand(5), CancellationToken.None);

        Assert.True(result.IsFailed);
        Assert.Equal(ErrorMessagesConstants.FailedToDeleteEntity(typeof(MediaCoverageItem)), result.Errors[0].Message);
        _reorderServiceMock.Verify(
            r => r.RenumberPriorityAsync<MediaCoverageItem>(It.IsAny<Expression<Func<MediaCoverageItem, bool>>?>()),
            Times.Never);
    }

    private void Setup(MediaCoverageItem? entity, int saveResult = 1)
    {
        _repositoryWrapperMock
            .Setup(r => r.MediaCoverageItemsRepository.GetFirstOrDefaultAsync(It.IsAny<QueryOptions<MediaCoverageItem>>()))
            .ReturnsAsync(entity);
        _repositoryWrapperMock.Setup(r => r.SaveChangesAsync()).ReturnsAsync(saveResult);
        _repositoryWrapperMock.Setup(r => r.BeginTransaction())
            .Returns(new TransactionScope(TransactionScopeAsyncFlowOption.Enabled));
    }

    private DeleteMediaCoverageItemHandler CreateHandler() => new(
        _repositoryWrapperMock.Object,
        _reorderServiceMock.Object);
}

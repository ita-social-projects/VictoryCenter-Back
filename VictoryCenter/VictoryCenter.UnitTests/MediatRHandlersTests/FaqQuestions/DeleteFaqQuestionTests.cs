using System.Data;
using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Moq;
using VictoryCenter.BLL.Commands.Admin.FaqQuestions.Delete;
using VictoryCenter.BLL.Constants;
using VictoryCenter.BLL.Interfaces.ReorderService;
using VictoryCenter.DAL.Entities;
using VictoryCenter.DAL.Enums;
using VictoryCenter.DAL.Repositories.Interfaces.Base;
using VictoryCenter.DAL.Repositories.Options;

namespace VictoryCenter.UnitTests.MediatRHandlersTests.FaqQuestions;

public class DeleteFaqQuestionTests
{
    private readonly Mock<IRepositoryWrapper> _mockRepoWrapper;
    private readonly Mock<IReorderService> _mockReorderService;
    private readonly Mock<IDbContextTransaction> _transactionMock = new();

    private readonly FaqQuestion _existingFaqQuestion = new()
    {
        Id = 1,
        QuestionText = new('Q', 15),
        AnswerText = new('A', 60),
        Status = Status.Draft,
        Placements = [
                    new FaqPlacement { PageId = 1, QuestionId = 1, Priority = 1 },
                    new FaqPlacement { PageId = 2, QuestionId = 1, Priority = 2 },
                    ],
        CreatedAt = DateTimeOffset.UtcNow.AddMinutes(-20)
    };

    public DeleteFaqQuestionTests()
    {
        _mockRepoWrapper = new Mock<IRepositoryWrapper>();
        _mockReorderService = new Mock<IReorderService>();
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    [InlineData(1000)]
    public async Task Handle_DtoIsInvalid_ShouldReturnFailure(long questionId)
    {
        SetupRepositoryWrapper();
        var command = new DeleteFaqQuestionCommand(questionId);
        var handler = new DeleteFaqQuestionHandler(_mockRepoWrapper.Object, _mockReorderService.Object);

        var result = await handler.Handle(command, CancellationToken.None);

        Assert.NotNull(result);
        Assert.True(result.IsFailed);
        Assert.Equal(ErrorMessagesConstants.NotFound(questionId, typeof(FaqQuestion)), result.Errors[0].Message);
    }

    [Fact]
    public async Task Handle_EntityExists_ShouldReturnOk()
    {
        SetupRepositoryWrapper(_existingFaqQuestion);
        SetupReorderService();
        var command = new DeleteFaqQuestionCommand(_existingFaqQuestion.Id);
        var handler = new DeleteFaqQuestionHandler(_mockRepoWrapper.Object, _mockReorderService.Object);

        var result = await handler.Handle(command, CancellationToken.None);

        Assert.NotNull(result);
        Assert.True(result.IsSuccess);
        Assert.Equal(result.Value, _existingFaqQuestion.Id);

        _mockReorderService.Verify(
            service => service.RenumberPriorityAsync(
                It.IsAny<Expression<Func<FaqPlacement, bool>>>()),
            Times.Exactly(2));

        _transactionMock.Verify(x => x.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_SaveChangesFails_ShouldReturnFailure()
    {
        SetupRepositoryWrapper(_existingFaqQuestion, 0);
        SetupReorderService();
        var command = new DeleteFaqQuestionCommand(_existingFaqQuestion.Id);
        var handler = new DeleteFaqQuestionHandler(_mockRepoWrapper.Object, _mockReorderService.Object);

        var result = await handler.Handle(command, CancellationToken.None);

        Assert.NotNull(result);
        Assert.True(result.IsFailed);
        Assert.Equal(ErrorMessagesConstants.FailedToDeleteEntity(typeof(FaqQuestion)), result.Errors[0].Message);
    }

    [Fact]
    public async Task Handle_DbExceptionThrown_ShouldReturnFailure()
    {
        _mockRepoWrapper.Setup(
            repoWrapper => repoWrapper.FaqQuestionsRepository.GetFirstOrDefaultAsync(
                It.IsAny<QueryOptions<FaqQuestion>>())).ReturnsAsync(_existingFaqQuestion);

        _mockRepoWrapper.Setup(
            repoWrapper => repoWrapper.FaqPlacementsRepository.DeleteRange(
                It.IsAny<IEnumerable<FaqPlacement>>()));

        _mockRepoWrapper.Setup(repoWrapper => repoWrapper.SaveChangesAsync()).ThrowsAsync(new DbUpdateException());
        _mockRepoWrapper.Setup(repoWrapper => repoWrapper.BeginTransactionAsync(IsolationLevel.Serializable, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_transactionMock.Object);

        SetupReorderService();

        var command = new DeleteFaqQuestionCommand(_existingFaqQuestion.Id);

        var handler = new DeleteFaqQuestionHandler(_mockRepoWrapper.Object, _mockReorderService.Object);
        var result = await handler.Handle(command, CancellationToken.None);

        Assert.NotNull(result);
        Assert.True(result.IsFailed);
        Assert.Equal(ErrorMessagesConstants.FailedToDeleteEntityInDatabase(typeof(FaqQuestion)), result.Errors[0].Message);
    }

    private void SetupReorderService()
    {
        _mockReorderService
            .Setup(service => service.RenumberPriorityAsync(
                It.IsAny<Expression<Func<FaqPlacement, bool>>>()))
            .Returns(Task.CompletedTask);
    }

    private void SetupRepositoryWrapper(FaqQuestion? entityToDelete = null, int saveResult = 1)
    {
        _mockRepoWrapper.Setup(
            repoWrapper => repoWrapper.FaqQuestionsRepository.GetFirstOrDefaultAsync(
                It.IsAny<QueryOptions<FaqQuestion>>())).ReturnsAsync(entityToDelete);

        _mockRepoWrapper.Setup(repoWrapper => repoWrapper.SaveChangesAsync()).ReturnsAsync(saveResult);

        _mockRepoWrapper.Setup(repoWrapper => repoWrapper.BeginTransactionAsync(IsolationLevel.Serializable, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_transactionMock.Object);

        _mockRepoWrapper.Setup(repoWrapper =>
            repoWrapper.FaqPlacementsRepository.DeleteRange(It.IsAny<IEnumerable<FaqPlacement>>()));

        _mockRepoWrapper.Setup(repoWrapper =>
            repoWrapper.FaqQuestionsRepository.Delete(It.IsAny<FaqQuestion>()));
    }
}

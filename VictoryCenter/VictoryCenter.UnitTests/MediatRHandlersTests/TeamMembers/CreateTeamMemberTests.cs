using System.Data;
using System.Linq.Expressions;
using AutoMapper;
using FluentResults;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Moq;
using VictoryCenter.BLL.Commands.Admin.TeamMembers.Create;
using VictoryCenter.BLL.Constants;
using VictoryCenter.BLL.DTOs.Admin.TeamMembers;
using VictoryCenter.BLL.Interfaces.ReorderService;
using VictoryCenter.DAL.Entities;
using VictoryCenter.DAL.Enums;
using VictoryCenter.DAL.Repositories.Interfaces.Base;
using VictoryCenter.DAL.Repositories.Options;

namespace VictoryCenter.UnitTests.MediatRHandlersTests.TeamMembers;

public class CreateTeamMemberTests
{
    private readonly Mock<IMapper> _mapperMock;
    private readonly Mock<IRepositoryWrapper> _repositoryWrapperMock;
    private readonly Mock<IValidator<CreateTeamMemberCommand>> _validator;
    private readonly Mock<IReorderService> _reorderServiceMock;
    private readonly Mock<IDbContextTransaction> _transactionMock = new();

    private readonly CreateTeamMemberDto _createTeamMemberDto = new()
    {
        FullName = "TestName",
        CategoryId = 1,
        Status = Status.Draft,
        Description = "Long description"
    };

    private readonly TeamMember _teamMember = new()
    {
        Id = 1,
        FullName = "TestName",
        Priority = 1,
        CategoryId = 1,
        Status = Status.Draft,
        Description = "Long description",
        Email = "Test@gmail.com",
        CreatedAt = DateTimeOffset.UtcNow.AddMinutes(-10)
    };

    private readonly TeamMemberDto _teamMemberDto = new()
    {
        Id = 1,
        FullName = "TestName",
        Priority = 1,
        CategoryId = 1,
        Status = Status.Draft,
        Description = "Long description"
    };

    private readonly TeamCategory _category = new()
    {
        Id = 1,
        Name = "Test",
        CreatedAt = DateTimeOffset.UtcNow.AddMinutes(-10)
    };

    public CreateTeamMemberTests()
    {
        _validator = new Mock<IValidator<CreateTeamMemberCommand>>();
        _mapperMock = new Mock<IMapper>();
        _repositoryWrapperMock = new Mock<IRepositoryWrapper>();
        _reorderServiceMock = new Mock<IReorderService>();
    }

    [Fact]
    public async Task CreateTeamMemberHandle_ShouldReturnTeamMemberDto_WhenCreationIsValid()
    {
        SetupDependencies(_teamMemberDto, _teamMember, 1);
        var handler = new CreateTeamMemberHandler(_repositoryWrapperMock.Object, _mapperMock.Object, _validator.Object, _reorderServiceMock.Object);

        Result<TeamMemberDto> result =
            await handler.Handle(new CreateTeamMemberCommand(_createTeamMemberDto), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);
        Assert.Equal(_teamMemberDto, result.Value);

        _transactionMock.Verify(x => x.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CreateTeamMemberHandle_ShouldReturnFailure_WhenSaveChangeFails()
    {
        var failMessage = ErrorMessagesConstants.FailedToCreateEntity(typeof(TeamMember));
        SetupDependencies(_teamMemberDto, _teamMember, -1);

        var handler = new CreateTeamMemberHandler(_repositoryWrapperMock.Object, _mapperMock.Object, _validator.Object, _reorderServiceMock.Object);

        Result<TeamMemberDto> result =
            await handler.Handle(new CreateTeamMemberCommand(_createTeamMemberDto), CancellationToken.None);

        Assert.True(result.IsFailed);
        Assert.Null(result.ValueOrDefault);
        Assert.Equal(failMessage, result.Errors[0].Message);
    }

    [Fact]
    public async Task CreateTeamMemberHandle_WhenCategoryIdIsInvalid_ShouldReturnFailure()
    {
        _repositoryWrapperMock
            .Setup(repositoryWrapper =>
                repositoryWrapper.TeamCategoriesRepository.GetFirstOrDefaultAsync(It.IsAny<QueryOptions<TeamCategory>>()))
            .ReturnsAsync((TeamCategory?)null);
        SetupMapper(_teamMemberDto, _teamMember);
        SetupValidator();
        SetupReorderService();

        var handler = new CreateTeamMemberHandler(_repositoryWrapperMock.Object, _mapperMock.Object, _validator.Object, _reorderServiceMock.Object);

        Result<TeamMemberDto> result =
            await handler.Handle(new CreateTeamMemberCommand(_createTeamMemberDto), CancellationToken.None);

        Assert.True(result.IsFailed);
        Assert.Null(result.ValueOrDefault);
        Assert.Equal(ErrorMessagesConstants.NotFound(_createTeamMemberDto.CategoryId, typeof(TeamCategory)), result.Errors[0].Message);
    }

    [Fact]
    public async Task CreateTeamMemberHandle_ShouldReturnFailure_WhenExceptionThrown()
    {
        var testMessage = "test message";
        SetupMapper(_teamMemberDto, _teamMember);
        _repositoryWrapperMock
            .Setup(repositoryWrapperMock =>
                repositoryWrapperMock.TeamMembersRepository.CreateAsync(It.IsAny<TeamMember>()))
            .ThrowsAsync(new DbUpdateException(testMessage));

        SetupReorderService();

        _repositoryWrapperMock.Setup(repositoryWrapper => repositoryWrapper.BeginTransactionAsync(IsolationLevel.Serializable, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_transactionMock.Object);

        _repositoryWrapperMock
            .Setup(repositoryWrapper =>
                repositoryWrapper.TeamCategoriesRepository.GetFirstOrDefaultAsync(It.IsAny<QueryOptions<TeamCategory>>()))
            .ReturnsAsync(_category);

        SetupValidator();

        var handler = new CreateTeamMemberHandler(_repositoryWrapperMock.Object, _mapperMock.Object, _validator.Object, _reorderServiceMock.Object);

        Result<TeamMemberDto> result =
            await handler.Handle(new CreateTeamMemberCommand(_createTeamMemberDto), CancellationToken.None);

        Assert.True(result.IsFailed);
        Assert.Null(result.ValueOrDefault);
        Assert.Equal(ErrorMessagesConstants.FailedToCreateEntityInDatabase(typeof(TeamMember)), result.Errors[0].Message);
    }

    private void SetupDependencies(TeamMemberDto memberDto, TeamMember member, int isSuccess)
    {
        SetupMapper(memberDto, member);
        SetupRepositoryWrapper(member, isSuccess);
        SetupValidator();
        SetupReorderService();
    }

    private void SetupMapper(TeamMemberDto teamMemberDto, TeamMember teamMember)
    {
        _mapperMock.Setup(mapper => mapper.Map<TeamMember>(It.IsAny<CreateTeamMemberDto>())).Returns(teamMember);
        _mapperMock.Setup(mapper => mapper.Map<TeamMemberDto>(It.IsAny<TeamMember>())).Returns(teamMemberDto);
    }

    private void SetupValidator()
    {
        _validator.Setup(v => v.ValidateAsync(It.IsAny<CreateTeamMemberCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ValidationResult());
    }

    private void SetupReorderService()
    {
        _reorderServiceMock.Setup(r => r.GetNextDisplayOrderAsync<TeamMember>(It.IsAny<Expression<Func<TeamMember, bool>>>()))
            .ReturnsAsync(1L);
    }

    private void SetupRepositoryWrapper(TeamMember teamMember, int isSuccess)
    {
        _repositoryWrapperMock.Setup(repositoryWrapper => repositoryWrapper.TeamMembersRepository
                .CreateAsync(It.IsAny<TeamMember>()))
            .ReturnsAsync(teamMember);

        _repositoryWrapperMock.Setup(repositoryWrapper => repositoryWrapper.SaveChangesAsync())
            .ReturnsAsync(isSuccess);

        _repositoryWrapperMock.Setup(repositoryWrapper => repositoryWrapper.BeginTransactionAsync(IsolationLevel.Serializable, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_transactionMock.Object);

        _repositoryWrapperMock
            .Setup(repositoryWrapper =>
                repositoryWrapper.TeamCategoriesRepository.GetFirstOrDefaultAsync(
                    It.IsAny<QueryOptions<TeamCategory>>()))
            .ReturnsAsync(_category);
    }
}

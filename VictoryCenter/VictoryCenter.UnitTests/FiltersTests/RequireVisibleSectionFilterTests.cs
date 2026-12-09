using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Routing;
using Moq;
using VictoryCenter.BLL.Queries.Public.SectionVisibility.IsHidden;
using VictoryCenter.DAL.Enums;
using VictoryCenter.WebAPI.Filters;

namespace VictoryCenter.UnitTests.FiltersTests;

public sealed class RequireVisibleSectionFilterTests
{
    private readonly Mock<IMediator> _mediatorMock = new();

    [Fact]
    public async Task OnActionExecutionAsync_WhenSectionIsHidden_ReturnsNotFoundWithoutRunningAction()
    {
        SetUpHidden(PublicSection.History, true);
        var (filter, context) = CreateFilter(PublicSection.History);
        var actionWasInvoked = false;

        await filter.OnActionExecutionAsync(context, () =>
        {
            actionWasInvoked = true;
            return Task.FromResult<ActionExecutedContext>(null!);
        });

        Assert.False(actionWasInvoked);
        var notFound = Assert.IsType<NotFoundObjectResult>(context.Result);
        Assert.Equal(StatusCodes.Status404NotFound, notFound.StatusCode);
    }

    [Fact]
    public async Task OnActionExecutionAsync_WhenSectionIsVisible_RunsAction()
    {
        SetUpHidden(PublicSection.EventsAndNews, false);
        var (filter, context) = CreateFilter(PublicSection.EventsAndNews);
        var actionWasInvoked = false;

        await filter.OnActionExecutionAsync(context, () =>
        {
            actionWasInvoked = true;
            return Task.FromResult<ActionExecutedContext>(null!);
        });

        Assert.True(actionWasInvoked);
        Assert.Null(context.Result);
    }

    [Fact]
    public async Task OnActionExecutionAsync_ChecksOnlyItsOwnSection()
    {
        SetUpHidden(PublicSection.History, true);
        SetUpHidden(PublicSection.EventsAndNews, false);
        var (filter, context) = CreateFilter(PublicSection.EventsAndNews);

        await filter.OnActionExecutionAsync(context, () => Task.FromResult<ActionExecutedContext>(null!));

        Assert.Null(context.Result);
        _mediatorMock.Verify(
            m => m.Send(new IsSectionHiddenQuery(PublicSection.History), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    private void SetUpHidden(PublicSection section, bool isHidden)
        => _mediatorMock
            .Setup(m => m.Send(new IsSectionHiddenQuery(section), It.IsAny<CancellationToken>()))
            .ReturnsAsync(isHidden);

    private (RequireVisibleSectionFilter Filter, ActionExecutingContext Context) CreateFilter(PublicSection section)
    {
        var httpContext = new DefaultHttpContext();
        var actionContext = new ActionContext(httpContext, new RouteData(), new ActionDescriptor());
        var context = new ActionExecutingContext(
            actionContext,
            new List<IFilterMetadata>(),
            new Dictionary<string, object?>(),
            controller: null!);

        var problemDetailsFactory = new Mock<ProblemDetailsFactory>();
        problemDetailsFactory
            .Setup(f => f.CreateProblemDetails(
                It.IsAny<HttpContext>(),
                It.IsAny<int?>(),
                It.IsAny<string?>(),
                It.IsAny<string?>(),
                It.IsAny<string?>(),
                It.IsAny<string?>()))
            .Returns((HttpContext _, int? status, string? _, string? _, string? _, string? _) =>
                new ProblemDetails { Status = status });

        return (new RequireVisibleSectionFilter(_mediatorMock.Object, problemDetailsFactory.Object, section), context);
    }
}

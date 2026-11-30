using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using VictoryCenter.BLL.Constants;
using VictoryCenter.BLL.DTOs.Concurrency.WebSocket;
using VictoryCenter.BLL.Interfaces.Concurrency;
using VictoryCenter.BLL.Options;
using VictoryCenter.WebAPI.Filters;
using VictoryCenter.WebAPI.Services.Concurrency;

namespace VictoryCenter.UnitTests.FiltersTests;

public sealed class RequireContentLockFilterTests
{
    [Fact]
    public async Task OnActionExecutionAsync_WhenWriteSucceeds_PublishesEntityChange()
    {
        var completionService = new Mock<IContentLockUpdateCompletionService>();
        completionService
            .Setup(service => service.CompleteAsync(It.IsAny<ContentLockResourceDto>()))
            .Returns(Task.CompletedTask);
        var manager = CreateLockManager();
        var (filter, context, next) = CreateFilter(manager.Object, completionService.Object, new OkResult());

        await filter.OnActionExecutionAsync(context, next);

        completionService.Verify(
            service => service.CompleteAsync(
                It.Is<ContentLockResourceDto>(resource =>
                    resource.ResourceType == ContentLockConstants.EventNewsResourceType
                    && resource.ResourceId == 1)),
            Times.Once);
    }

    [Fact]
    public async Task OnActionExecutionAsync_WhenWriteFails_DoesNotPublishEntityChange()
    {
        var completionService = new Mock<IContentLockUpdateCompletionService>();
        completionService
            .Setup(service => service.CompleteAsync(It.IsAny<ContentLockResourceDto>()))
            .Returns(Task.CompletedTask);
        var manager = CreateLockManager();
        var (filter, context, next) = CreateFilter(manager.Object, completionService.Object, new NotFoundResult());

        await filter.OnActionExecutionAsync(context, next);

        completionService.Verify(
            service => service.CompleteAsync(It.IsAny<ContentLockResourceDto>()),
            Times.Never);
    }

    [Fact]
    public async Task OnActionExecutionAsync_WhenRouteIdIsNonPositive_AllowsActionValidation()
    {
        var completionService = new Mock<IContentLockUpdateCompletionService>();
        var manager = CreateLockManager();
        var (filter, context, next) = CreateFilter(
            manager.Object,
            completionService.Object,
            new BadRequestResult());
        context.RouteData.Values["id"] = "0";
        var actionWasInvoked = false;

        await filter.OnActionExecutionAsync(context, () =>
        {
            actionWasInvoked = true;
            return next();
        });

        Assert.True(actionWasInvoked);
        manager.Verify(
            lockManager => lockManager.TryBeginUpdate(
                It.IsAny<string>(),
                It.IsAny<ContentLockResourceDto>(),
                It.IsAny<string>(),
                It.IsAny<string>()),
            Times.Never);
        completionService.Verify(
            service => service.CompleteAsync(It.IsAny<ContentLockResourceDto>()),
            Times.Never);
    }

    private static Mock<IContentLockManager> CreateLockManager()
    {
        var manager = new Mock<IContentLockManager>();
        manager
            .Setup(lockManager => lockManager.TryBeginUpdate(
                "lock-id",
                It.Is<ContentLockResourceDto>(resource =>
                    resource.ResourceType == ContentLockConstants.EventNewsResourceType
                    && resource.ResourceId == 1),
                "admin@example.test",
                "connection-id"))
            .Returns(true);
        manager
            .Setup(lockManager => lockManager.EndUpdate(
                "lock-id",
                It.IsAny<ContentLockResourceDto>(),
                "admin@example.test",
                "connection-id"))
            .Returns((ContentLockLifecycleDto?)null);
        return manager;
    }

    private static (
        RequireContentLockFilter Filter,
        ActionExecutingContext Context,
        ActionExecutionDelegate Next) CreateFilter(
        IContentLockManager manager,
        IContentLockUpdateCompletionService completionService,
        IActionResult result)
    {
        var httpContext = new DefaultHttpContext();
        httpContext.Request.Method = HttpMethods.Put;
        httpContext.Request.Headers[ContentLockConstants.LockIdHeader] = "lock-id";
        httpContext.Request.Headers[ContentLockConstants.ConnectionIdHeader] = "connection-id";
        httpContext.User = new ClaimsPrincipal(
            new ClaimsIdentity([new Claim(ClaimTypes.Email, "admin@example.test")], "test"));

        var actionContext = new ActionContext(httpContext, new RouteData(), new ActionDescriptor());
        actionContext.RouteData.Values["id"] = "1";
        var filters = new List<IFilterMetadata>();
        var context = new ActionExecutingContext(
            actionContext,
            filters,
            new Dictionary<string, object?>(),
            new object());
        var executedContext = new ActionExecutedContext(actionContext, filters, new object())
        {
            Result = result,
        };

        var filter = new RequireContentLockFilter(
            manager,
            Mock.Of<IContentLockNotifier>(),
            Mock.Of<ILogger<RequireContentLockFilter>>(),
            completionService,
            Mock.Of<ProblemDetailsFactory>(),
            Options.Create(new ContentLockOptions { EnforcementEnabled = true }),
            new ContentLockResourcePolicy(),
            ContentLockConstants.EventNewsResourceType,
            "id",
            0);

        return (filter, context, () => Task.FromResult(executedContext));
    }
}

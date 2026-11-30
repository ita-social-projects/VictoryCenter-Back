using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.Extensions.Options;
using VictoryCenter.BLL.Constants;
using VictoryCenter.BLL.DTOs.Concurrency.WebSocket;
using VictoryCenter.BLL.Interfaces.Concurrency;
using VictoryCenter.BLL.Options;

namespace VictoryCenter.WebAPI.Filters;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class RequireContentLockAttribute : TypeFilterAttribute
{
    public RequireContentLockAttribute(string resourceType, string routeValueName)
        : base(typeof(RequireContentLockFilter))
    {
        Arguments = [resourceType, routeValueName, 0L];
    }

    public RequireContentLockAttribute(string resourceType)
        : base(typeof(RequireContentLockFilter))
    {
        Arguments = [resourceType, string.Empty, 1L];
    }
}

public sealed class RequireContentLockFilter : IAsyncActionFilter
{
    private readonly IContentLockManager _lockManager;
    private readonly IContentLockNotifier _notifier;
    private readonly ILogger<RequireContentLockFilter> _logger;
    private readonly IContentLockUpdateCompletionService _completionService;
    private readonly ProblemDetailsFactory _problemDetailsFactory;
    private readonly ContentLockOptions _options;
    private readonly IContentLockResourcePolicy _resourcePolicy;
    private readonly string _resourceType;
    private readonly string _routeValueName;
    private readonly long _fixedResourceId;

    public RequireContentLockFilter(
        IContentLockManager lockManager,
        IContentLockNotifier notifier,
        ILogger<RequireContentLockFilter> logger,
        IContentLockUpdateCompletionService completionService,
        ProblemDetailsFactory problemDetailsFactory,
        IOptions<ContentLockOptions> options,
        IContentLockResourcePolicy resourcePolicy,
        string resourceType,
        string routeValueName,
        long fixedResourceId)
    {
        _lockManager = lockManager;
        _notifier = notifier;
        _logger = logger;
        _completionService = completionService;
        _problemDetailsFactory = problemDetailsFactory;
        _options = options.Value;
        _resourcePolicy = resourcePolicy;
        _resourceType = resourceType;
        _routeValueName = routeValueName;
        _fixedResourceId = fixedResourceId;
    }

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        context.HttpContext.Response.Headers["X-Content-Lock-Enforced"] = _options.EnforcementEnabled ? "true" : "false";
        if (!IsMutation(context.HttpContext.Request.Method))
        {
            await next();
            return;
        }

        if (!TryGetResource(context, out var resource))
        {
            if (_options.EnforcementEnabled && !HasNonPositiveRouteId(context))
            {
                context.Result = LockedResult(context.HttpContext);
                return;
            }

            await next();
            return;
        }

        ContentLockSessionDto session = default!;
        if (_options.EnforcementEnabled
            && (!TryGetSession(context, resource, out session)
                || !_lockManager.TryBeginUpdate(
                    session.LockId,
                    resource,
                    session.OwnerIdentity,
                    session.ConnectionId)))
        {
            context.Result = LockedResult(context.HttpContext);
            return;
        }

        if (_options.EnforcementEnabled)
        {
            context.HttpContext.Items[ContentLockConstants.SessionItemKey] = session;
        }

        try
        {
            var executed = await next();
            if (executed.Exception is null
                && executed.Result is IStatusCodeActionResult { StatusCode: var statusCode }
                && statusCode is >= StatusCodes.Status200OK and < StatusCodes.Status300MultipleChoices)
            {
                await _completionService.CompleteAsync(resource);
            }
        }
        finally
        {
            if (_options.EnforcementEnabled)
            {
                var releasedLock = _lockManager.EndUpdate(
                    session.LockId,
                    resource,
                    session.OwnerIdentity,
                    session.ConnectionId);
                if (releasedLock is not null)
                {
                    await NotifyLockReleasedSafelyAsync(releasedLock);
                }
            }
        }
    }

    private bool TryGetResource(
        ActionContext context,
        out ContentLockResourceDto resource)
    {
        var resourceId = _fixedResourceId;
        if (!string.IsNullOrEmpty(_routeValueName))
        {
            if (!long.TryParse(context.RouteData.Values.GetValueOrDefault(_routeValueName)?.ToString(), out var routeId)
                || routeId <= 0)
            {
                resource = default!;
                return false;
            }

            resourceId = routeId;
        }

        if (resourceId <= 0)
        {
            resource = default!;
            return false;
        }

        resource = new ContentLockResourceDto
        {
            ResourceType = _resourceType,
            ResourceId = resourceId,
        };
        return _resourcePolicy.IsSupported(resource);
    }

    private bool HasNonPositiveRouteId(ActionContext context)
        => !string.IsNullOrEmpty(_routeValueName)
           && long.TryParse(context.RouteData.Values.GetValueOrDefault(_routeValueName)?.ToString(), out var routeId)
           && routeId <= 0;

    private bool TryGetSession(
        ActionContext context,
        ContentLockResourceDto resource,
        out ContentLockSessionDto session)
    {
        session = default!;
        if (!context.HttpContext.Request.Headers.TryGetValue(ContentLockConstants.LockIdHeader, out var lockId)
            || string.IsNullOrWhiteSpace(lockId))
        {
            return false;
        }

        if (!context.HttpContext.Request.Headers.TryGetValue(ContentLockConstants.ConnectionIdHeader, out var connectionId)
            || string.IsNullOrWhiteSpace(connectionId))
        {
            return false;
        }

        var ownerIdentity = context.HttpContext.User.FindFirstValue(ClaimTypes.Email);
        if (string.IsNullOrWhiteSpace(ownerIdentity))
        {
            return false;
        }

        session = new ContentLockSessionDto
        {
            LockId = lockId.ToString(),
            OwnerIdentity = ownerIdentity,
            ConnectionId = connectionId.ToString(),
        };
        return true;
    }

    private static bool IsMutation(string method)
        => HttpMethods.IsPost(method)
           || HttpMethods.IsPut(method)
           || HttpMethods.IsPatch(method)
           || HttpMethods.IsDelete(method);

    private ObjectResult LockedResult(HttpContext httpContext)
    {
        var details = _problemDetailsFactory.CreateProblemDetails(
            httpContext,
            statusCode: StatusCodes.Status423Locked,
            detail: ContentLockConstants.ValidLockRequiredMessage);
        return new ObjectResult(details) { StatusCode = StatusCodes.Status423Locked };
    }

    private async Task NotifyLockReleasedSafelyAsync(ContentLockLifecycleDto releasedLock)
    {
        try
        {
            await _notifier.NotifyLockReleasedAsync(releasedLock);
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Unable to publish a content-lock release notification after an update completed.");
        }
    }
}

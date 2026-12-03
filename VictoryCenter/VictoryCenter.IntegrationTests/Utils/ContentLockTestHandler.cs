using System.Reflection;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.ActionConstraints;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Routing.Template;
using Microsoft.Extensions.DependencyInjection;
using VictoryCenter.BLL.Constants;
using VictoryCenter.BLL.DTOs.Concurrency.WebSocket;
using VictoryCenter.BLL.Interfaces.Concurrency;
using VictoryCenter.WebAPI.Filters;

namespace VictoryCenter.IntegrationTests.Utils;

public sealed class ContentLockTestHandler : DelegatingHandler
{
    private const string TestAdminEmail = "testadmin@victorycenter.com";

    private readonly IContentLockManager _lockManager;
    private readonly IReadOnlyList<ProtectedAction> _protectedActions;

    public ContentLockTestHandler(IServiceProvider serviceProvider)
    {
        _lockManager = serviceProvider.GetRequiredService<IContentLockManager>();
        var actionDescriptors = serviceProvider.GetRequiredService<IActionDescriptorCollectionProvider>();
        _protectedActions = actionDescriptors.ActionDescriptors.Items
            .OfType<ControllerActionDescriptor>()
            .Select(CreateProtectedAction)
            .Where(action => action is not null)
            .Select(action => action!)
            .ToArray();
    }

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        if (!IsWriteRequest(request.Method)
            || request.Headers.Contains(ContentLockConstants.LockIdHeader)
            || request.Headers.Contains(ContentLockConstants.ConnectionIdHeader)
            || request.RequestUri is null
            || !TryGetResource(request.RequestUri, request.Method, out var resource))
        {
            return await base.SendAsync(request, cancellationToken);
        }

        var connectionId = Guid.NewGuid().ToString("N");
        var acquisition = _lockManager.Acquire(resource, TestAdminEmail, connectionId);
        if (!acquisition.Acquired || acquisition.LockId is null)
        {
            throw new InvalidOperationException($"Unable to acquire test content lock for {resource.Key}.");
        }

        request.Headers.Add(ContentLockConstants.LockIdHeader, acquisition.LockId);
        request.Headers.Add(ContentLockConstants.ConnectionIdHeader, connectionId);
        try
        {
            return await base.SendAsync(request, cancellationToken);
        }
        finally
        {
            _lockManager.Release(acquisition.LockId, resource, TestAdminEmail, connectionId);
        }
    }

    private static ProtectedAction? CreateProtectedAction(ControllerActionDescriptor descriptor)
    {
        var attribute = descriptor.MethodInfo.GetCustomAttribute<RequireContentLockAttribute>()
                       ?? descriptor.ControllerTypeInfo.GetCustomAttribute<RequireContentLockAttribute>();
        if (attribute?.Arguments is not [string resourceType, string routeValueName, long fixedResourceId]
            || string.IsNullOrWhiteSpace(descriptor.AttributeRouteInfo?.Template))
        {
            return null;
        }

        var httpMethods = descriptor.ActionConstraints?
            .OfType<HttpMethodActionConstraint>()
            .SelectMany(constraint => constraint.HttpMethods)
            .ToHashSet(StringComparer.OrdinalIgnoreCase) ?? [];
        var matcher = new TemplateMatcher(
            TemplateParser.Parse(descriptor.AttributeRouteInfo.Template),
            new RouteValueDictionary());

        return new ProtectedAction(matcher, httpMethods, resourceType, routeValueName, fixedResourceId);
    }

    private static bool IsWriteRequest(HttpMethod method)
        => method == HttpMethod.Post
           || method == HttpMethod.Put
           || method == HttpMethod.Delete
           || method.Method.Equals("PATCH", StringComparison.OrdinalIgnoreCase);

    private bool TryGetResource(Uri uri, HttpMethod method, out ContentLockResourceDto resource)
    {
        var path = new PathString(uri.AbsolutePath);
        foreach (var action in _protectedActions)
        {
            if (action.HttpMethods.Count > 0 && !action.HttpMethods.Contains(method.Method))
            {
                continue;
            }

            var routeValues = new RouteValueDictionary();
            if (!action.Matcher.TryMatch(path, routeValues))
            {
                continue;
            }

            var resourceId = action.FixedResourceId;
            if (!string.IsNullOrEmpty(action.RouteValueName))
            {
                if (!routeValues.TryGetValue(action.RouteValueName, out var value)
                    || !long.TryParse(value?.ToString(), out resourceId))
                {
                    continue;
                }
            }

            if (resourceId <= 0)
            {
                continue;
            }

            resource = new ContentLockResourceDto
            {
                ResourceType = action.ResourceType,
                ResourceId = resourceId,
            };
            return true;
        }

        resource = default!;
        return false;
    }

    private sealed record ProtectedAction(
        TemplateMatcher Matcher,
        HashSet<string> HttpMethods,
        string ResourceType,
        string RouteValueName,
        long FixedResourceId);
}

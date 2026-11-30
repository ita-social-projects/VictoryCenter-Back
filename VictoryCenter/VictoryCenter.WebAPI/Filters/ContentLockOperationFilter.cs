using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;
using VictoryCenter.BLL.Constants;

namespace VictoryCenter.WebAPI.Filters;

public sealed class ContentLockOperationFilter : IOperationFilter
{
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        var requiresContentLock = context.ApiDescription.HttpMethod is "POST" or "PUT" or "PATCH" or "DELETE"
                                  && (context.MethodInfo.GetCustomAttributes(true).OfType<RequireContentLockAttribute>().Any()
                                      || context.MethodInfo.DeclaringType?
                                          .GetCustomAttributes(true)
                                          .OfType<RequireContentLockAttribute>()
                                          .Any() == true);
        if (!requiresContentLock)
        {
            return;
        }

        operation.Parameters ??= [];
        AddHeader(
            operation,
            ContentLockConstants.LockIdHeader,
            "Opaque lock id returned by the content-lock hub. Required when ContentLock:EnforcementEnabled is true.");
        AddHeader(
            operation,
            ContentLockConstants.ConnectionIdHeader,
            "Active SignalR connection id that owns the lock. Required when ContentLock:EnforcementEnabled is true.");
        operation.Responses.TryAdd(
            StatusCodes.Status423Locked.ToString(),
            new OpenApiResponse
            {
                Description = "A valid content lock is required, or the lock belongs to another connection."
            });
    }

    private static void AddHeader(OpenApiOperation operation, string name, string description)
    {
        operation.Parameters.Add(new OpenApiParameter
        {
            Name = name,
            Description = description,
            In = ParameterLocation.Header,
            Required = false,
            Schema = new OpenApiSchema { Type = "string" }
        });
    }
}

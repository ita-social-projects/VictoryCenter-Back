using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using VictoryCenter.BLL.Queries.Public.SectionVisibility.IsHidden;
using VictoryCenter.DAL.Enums;

namespace VictoryCenter.WebAPI.Filters;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class RequireVisibleSectionAttribute : TypeFilterAttribute
{
    public RequireVisibleSectionAttribute(PublicSection section)
        : base(typeof(RequireVisibleSectionFilter))
    {
        Arguments = [section];
    }
}

public sealed class RequireVisibleSectionFilter : IAsyncActionFilter
{
    private readonly IMediator _mediator;
    private readonly ProblemDetailsFactory _problemDetailsFactory;
    private readonly PublicSection _section;

    public RequireVisibleSectionFilter(
        IMediator mediator,
        ProblemDetailsFactory problemDetailsFactory,
        PublicSection section)
    {
        _mediator = mediator;
        _problemDetailsFactory = problemDetailsFactory;
        _section = section;
    }

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var httpContext = context.HttpContext;

        if (await _mediator.Send(new IsSectionHiddenQuery(_section), httpContext.RequestAborted))
        {
            context.Result = new NotFoundObjectResult(
                _problemDetailsFactory.CreateProblemDetails(httpContext, StatusCodes.Status404NotFound));
            return;
        }

        await next();
    }
}

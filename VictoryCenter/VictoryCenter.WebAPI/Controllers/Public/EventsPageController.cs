using Microsoft.AspNetCore.Mvc;
using VictoryCenter.BLL.DTOs.Public.EventsPage;
using VictoryCenter.BLL.Queries.Public.EventsPage.Get;
using VictoryCenter.DAL.Enums;
using VictoryCenter.WebAPI.Controllers.Common;
using VictoryCenter.WebAPI.Filters;

namespace VictoryCenter.WebAPI.Controllers.Public;

[RequireVisibleSection(PublicSection.EventsAndNews)]
public class EventsPageController : PublicApiController
{
    [HttpGet("public")]
    [ProducesResponseType(typeof(PublicEventsPageDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetPublic()
        => HandleResult(await Mediator.Send(new GetPublicEventsPageQuery()));
}

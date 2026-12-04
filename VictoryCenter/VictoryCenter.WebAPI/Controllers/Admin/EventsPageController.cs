using Microsoft.AspNetCore.Mvc;
using VictoryCenter.BLL.Constants;
using VictoryCenter.BLL.Commands.Admin.EventsPage.Update;
using VictoryCenter.BLL.DTOs.Admin.EventsPage;
using VictoryCenter.BLL.Queries.Admin.EventsPage.Get;
using VictoryCenter.WebAPI.Filters;
using VictoryCenter.WebAPI.Controllers.Common;

namespace VictoryCenter.WebAPI.Controllers.Admin;

[Route("api/EventsPage")]
[RequireContentLock(ContentLockConstants.EventsPageResourceType)]
public class EventsPageController : AuthorizedApiController
{
    [HttpGet]
    [ProducesResponseType(typeof(EventsIntroSectionDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetEventsIntroSection()
        => HandleResult(await Mediator.Send(new GetEventsIntroSectionQuery()));

    [HttpPut("description")]
    [ProducesResponseType(typeof(EventsIntroSectionDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateDescription([FromBody] UpdateEventsPageDescriptionDto dto)
        => HandleResult(await Mediator.Send(new UpdateEventsPageDescriptionCommand(dto)));

    [HttpPut("events-block-title")]
    [ProducesResponseType(typeof(EventsIntroSectionDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateEventsBlockTitle([FromBody] UpdateEventsBlockTitleDto dto)
        => HandleResult(await Mediator.Send(new UpdateEventsBlockTitleCommand(dto)));

    [HttpPost("events-block-title/toggle-visibility")]
    [ProducesResponseType(typeof(EventsIntroSectionDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ToggleEventsBlockTitleVisibility()
        => HandleResult(await Mediator.Send(new ToggleEventsBlockTitleVisibilityCommand()));

    [HttpPost("description/toggle-visibility")]
    [ProducesResponseType(typeof(EventsIntroSectionDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ToggleDescriptionVisibility()
        => HandleResult(await Mediator.Send(new ToggleEventsPageDescriptionVisibilityCommand()));

    [HttpPost("toggle-section-visibility")]
    [ProducesResponseType(typeof(EventsIntroSectionDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ToggleEventsSectionVisibility()
        => HandleResult(await Mediator.Send(new ToggleEventsSectionVisibilityCommand()));
}

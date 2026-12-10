using Microsoft.AspNetCore.Mvc;
using VictoryCenter.BLL.Constants;
using VictoryCenter.BLL.Commands.Admin.History.Update;
using VictoryCenter.BLL.DTOs.Admin.HistorySection;
using VictoryCenter.BLL.Queries.Public.HistorySections.GetAll;
using VictoryCenter.WebAPI.Filters;
using VictoryCenter.WebAPI.Controllers.Common;

namespace VictoryCenter.WebAPI.Controllers.Admin;

[RequireContentLock(ContentLockConstants.HistoryResourceType)]
public class HistoryController : AuthorizedApiController
{
    [HttpGet("admin")]
    [ProducesResponseType(typeof(List<HistorySectionDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetSections()
    {
        return HandleResult(await Mediator.Send(new GetAllHistorySectionsQuery()));
    }

    [HttpPut]
    public async Task<IActionResult> UpdateSections([FromBody] List<UpdateHistorySectionDto> updateSections)
    {
        return HandleResult(await Mediator.Send(new UpdateHistorySectionsCommand(updateSections)));
    }
}

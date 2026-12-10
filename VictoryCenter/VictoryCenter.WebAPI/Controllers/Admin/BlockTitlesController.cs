using Microsoft.AspNetCore.Mvc;
using VictoryCenter.BLL.Commands.Admin.BlockTitles.Update;
using VictoryCenter.BLL.Constants;
using VictoryCenter.BLL.DTOs.Admin.BlockTitles;
using VictoryCenter.BLL.Queries.Admin.BlockTitles.GetAll;
using VictoryCenter.WebAPI.Controllers.Common;
using VictoryCenter.WebAPI.Filters;

namespace VictoryCenter.WebAPI.Controllers.Admin;

[RequireContentLock(ContentLockConstants.BlockTitleResourceType)]
public class BlockTitlesController : AuthorizedApiController
{
    [HttpGet]
    [ProducesResponseType(typeof(List<BlockTitleDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetBlockTitles()
    {
        return HandleResult(await Mediator.Send(new GetAllBlockTitlesQuery()));
    }

    [HttpPut("{key}")]
    [ProducesResponseType(typeof(BlockTitleDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status423Locked)]
    public async Task<IActionResult> UpdateBlockTitle(string key, [FromBody] UpdateBlockTitleDto blockTitle)
    {
        return HandleResult(await Mediator.Send(new UpdateBlockTitleCommand(key, blockTitle)));
    }
}

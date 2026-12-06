using Microsoft.AspNetCore.Mvc;
using VictoryCenter.BLL.DTOs.Admin.BlockTitles;
using VictoryCenter.BLL.Queries.Admin.BlockTitles.GetAll;
using VictoryCenter.WebAPI.Controllers.Common;

namespace VictoryCenter.WebAPI.Controllers.Admin;

public class BlockTitlesController : AuthorizedApiController
{
    [HttpGet]
    [ProducesResponseType(typeof(List<BlockTitleDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetBlockTitles()
    {
        return HandleResult(await Mediator.Send(new GetAllBlockTitlesQuery()));
    }
}

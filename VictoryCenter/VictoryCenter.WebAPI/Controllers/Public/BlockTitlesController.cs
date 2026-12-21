using Microsoft.AspNetCore.Mvc;
using VictoryCenter.BLL.DTOs.Public.BlockTitles;
using VictoryCenter.BLL.Queries.Public.BlockTitles.GetAll;
using VictoryCenter.WebAPI.Controllers.Common;

namespace VictoryCenter.WebAPI.Controllers.Public;

public class BlockTitlesController : PublicApiController
{
    [HttpGet("public")]
    [ProducesResponseType(typeof(List<PublicBlockTitleDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetPublicBlockTitles()
    {
        return HandleResult(await Mediator.Send(new GetPublicBlockTitlesQuery()));
    }
}

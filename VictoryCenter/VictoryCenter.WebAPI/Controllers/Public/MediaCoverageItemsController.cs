using Microsoft.AspNetCore.Mvc;
using VictoryCenter.BLL.DTOs.Public.MediaCoverageItems;
using VictoryCenter.BLL.Queries.Public.MediaCoverageItems.GetPublished;
using VictoryCenter.WebAPI.Controllers.Common;

namespace VictoryCenter.WebAPI.Controllers.Public;

public class MediaCoverageItemsController : PublicApiController
{
    [HttpGet("published")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(List<PublishedMediaCoverageItemDto>))]
    public async Task<IActionResult> GetPublishedMediaCoverageItems()
    {
        return HandleResult(await Mediator.Send(new GetPublishedMediaCoverageItemsQuery()));
    }
}

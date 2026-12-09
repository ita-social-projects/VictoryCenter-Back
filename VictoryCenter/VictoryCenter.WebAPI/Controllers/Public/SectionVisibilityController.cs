using Microsoft.AspNetCore.Mvc;
using VictoryCenter.BLL.DTOs.Common.SectionVisibility;
using VictoryCenter.BLL.Queries.Public.SectionVisibility.GetAll;
using VictoryCenter.WebAPI.Controllers.Common;

namespace VictoryCenter.WebAPI.Controllers.Public;

public class SectionVisibilityController : PublicApiController
{
    [HttpGet]
    [ProducesResponseType(typeof(List<SectionVisibilityDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll()
        => HandleResult(await Mediator.Send(new GetAllSectionVisibilitiesQuery()));
}

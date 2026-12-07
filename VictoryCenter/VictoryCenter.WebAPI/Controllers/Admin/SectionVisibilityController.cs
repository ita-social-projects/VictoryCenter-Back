using Microsoft.AspNetCore.Mvc;
using VictoryCenter.BLL.Commands.Admin.SectionVisibility.Update;
using VictoryCenter.BLL.DTOs.Common.SectionVisibility;
using VictoryCenter.DAL.Enums;
using VictoryCenter.WebAPI.Controllers.Common;

namespace VictoryCenter.WebAPI.Controllers.Admin;

public class SectionVisibilityController : AuthorizedApiController
{
    [HttpPut("{section}")]
    [ProducesResponseType(typeof(SectionVisibilityDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(
        [FromRoute] PublicSection section,
        [FromBody] UpdateSectionVisibilityDto dto)
        => HandleResult(await Mediator.Send(new UpdateSectionVisibilityCommand(section, dto)));
}

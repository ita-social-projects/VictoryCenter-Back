using Microsoft.AspNetCore.Mvc;
using VictoryCenter.BLL.Constants;
using VictoryCenter.BLL.Commands.Admin.Localization.WhoWeAreContents.Create;
using VictoryCenter.BLL.Commands.Admin.Localization.WhoWeAreContents.Update;
using VictoryCenter.BLL.DTOs.Admin.Localization.WhoWeAreContents;
using VictoryCenter.DAL.Enums;
using VictoryCenter.WebAPI.Filters;
using VictoryCenter.WebAPI.Controllers.Common;

namespace VictoryCenter.WebAPI.Controllers.Admin.Localization;

[RequireContentLock(ContentLockConstants.WhoWeAreContentResourceType)]
public class WhoWeAreContentLocalizationsController : AuthorizedApiController
{
    [HttpPost("{sectionType}")]
    [ProducesResponseType(typeof(List<WhoWeAreContentLocalizationDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CreateWhoWeAreContentLocalization([FromBody] List<CreateWhoWeAreContentLocalizationDto> dtos, SectionType sectionType)
    {
        return HandleResult(await Mediator.Send(new CreateWhoWeAreContentLocalizationCommand(sectionType, dtos)));
    }

    [HttpPut("{sectionType}")]
    [ProducesResponseType(typeof(List<WhoWeAreContentLocalizationDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateWhoWeAreContentLocalization([FromBody] List<UpdateWhoWeAreContentLocalizationDto> dtos, SectionType sectionType)
    {
        return HandleResult(await Mediator.Send(new UpdateWhoWeAreContentLocalizationCommand(sectionType, dtos)));
    }
}

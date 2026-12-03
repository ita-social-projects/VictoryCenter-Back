using Microsoft.AspNetCore.Mvc;
using VictoryCenter.BLL.Constants;
using VictoryCenter.BLL.Commands.Admin.Localization.HippotherapyProgram.Create;
using VictoryCenter.BLL.Commands.Admin.Localization.HippotherapyProgram.Update;
using VictoryCenter.BLL.DTOs.Admin.Localization.HippotherapyProgram;
using VictoryCenter.WebAPI.Filters;
using VictoryCenter.BLL.Queries.Admin.Localization.HippotherapyPrograms.GetByEntityId;
using VictoryCenter.BLL.Queries.Admin.Localization.HippotherapyPrograms.GetByLanguageId;
using VictoryCenter.WebAPI.Controllers.Common;

namespace VictoryCenter.WebAPI.Controllers.Admin.Localization;

[RequireContentLock(ContentLockConstants.HippotherapyProgramResourceType)]
public class HippotherapyProgramLocalizationsController : AuthorizedApiController
{
    [HttpGet("admin/entityId/{id:long}")]
    [ProducesResponseType(typeof(IEnumerable<HippotherapyProgramLocalizationDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetByEntityId(long id)
    {
        return HandleResult(await Mediator.Send(new GetHippotherapyProgramLocalizationByEntityIdQuery(id)));
    }

    [HttpGet("admin/languageId/{id:long}")]
    [ProducesResponseType(typeof(IEnumerable<HippotherapyProgramLocalizationDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetByLanguageId(long id)
    {
        return HandleResult(await Mediator.Send(new GetHippotherapyProgramLocalizationByLanguageIdQuery(id)));
    }

    [HttpPost]
    [ProducesResponseType(typeof(HippotherapyProgramLocalizationDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult> CreateHippotherapyProgramLocalization([FromBody] CreateHippotherapyProgramLocalizationDto createHippotherapyProgramLocalizationDto)
    {
        return HandleResult(await Mediator.Send(new CreateHippotherapyProgramLocalizationCommand(createHippotherapyProgramLocalizationDto)));
    }

    [HttpPut("{entityId:long}/{languageId:long}")]
    [ProducesResponseType(typeof(HippotherapyProgramLocalizationDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateHippotherapyProgramLocalization(
        [FromBody] UpdateHippotherapyProgramLocalizationDto updateHippotherapyProgramLocalizationDto,
        [FromRoute(Name = "entityId")] long EntityId,
        [FromRoute(Name = "languageId")] long LanguageId)
    {
        return HandleResult(await Mediator.Send(new UpdateHippotherapyProgramLocalizationCommand(updateHippotherapyProgramLocalizationDto, EntityId, LanguageId)));
    }
}

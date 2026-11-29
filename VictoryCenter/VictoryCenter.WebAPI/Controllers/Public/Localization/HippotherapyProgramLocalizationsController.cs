using Microsoft.AspNetCore.Mvc;
using VictoryCenter.BLL.DTOs.Admin.Localization.HippotherapyProgram;
using VictoryCenter.BLL.Queries.Admin.Localization;
using VictoryCenter.BLL.Queries.Admin.Localization.HippotherapyPrograms.GetByEntityId;
using VictoryCenter.BLL.Queries.Admin.Localization.HippotherapyPrograms.GetByLanguageId;
using VictoryCenter.WebAPI.Controllers.Common;

namespace VictoryCenter.WebAPI.Controllers.Public.Localization;

public class HippotherapyProgramLocalizationsController : PublicApiController
{
    [HttpGet("entityId/{id:long}")]
    [ProducesResponseType(typeof(IEnumerable<HippotherapyProgramLocalizationDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetByEntityId(long id)
    {
        return HandleResult(await Mediator.Send(new GetHippotherapyProgramLocalizationByEntityIdQuery(id, LocalizationReadScope.Published)));
    }

    [HttpGet("languageId/{id:long}")]
    [ProducesResponseType(typeof(IEnumerable<HippotherapyProgramLocalizationDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetByLanguageId(long id)
    {
        return HandleResult(await Mediator.Send(new GetHippotherapyProgramLocalizationByLanguageIdQuery(id, LocalizationReadScope.Published)));
    }
}

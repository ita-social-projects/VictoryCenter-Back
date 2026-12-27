using Microsoft.AspNetCore.Mvc;
using VictoryCenter.BLL.DTOs.Admin.Localization.ScientificPublications;
using VictoryCenter.BLL.Queries.Admin.Localization;
using VictoryCenter.BLL.Queries.Admin.Localization.ScientificPublications.GetByEntityId;
using VictoryCenter.BLL.Queries.Admin.Localization.ScientificPublications.GetByLanguageId;
using VictoryCenter.WebAPI.Controllers.Common;

namespace VictoryCenter.WebAPI.Controllers.Public.Localization;

public class ScientificPublicationLocalizationsController : PublicApiController
{
    [HttpGet("entityId/{id:long}")]
    [ProducesResponseType(typeof(List<ScientificPublicationLocalizationDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetByEntityId(long id)
    {
        return HandleResult(await Mediator.Send(
            new GetScientificPublicationLocalizationsByEntityIdQuery(id, LocalizationReadScope.Published)));
    }

    [HttpGet("languageId/{id:long}")]
    [ProducesResponseType(typeof(List<ScientificPublicationLocalizationDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetByLanguageId(long id)
    {
        return HandleResult(await Mediator.Send(
            new GetScientificPublicationLocalizationsByLanguageIdQuery(id, LocalizationReadScope.Published)));
    }
}

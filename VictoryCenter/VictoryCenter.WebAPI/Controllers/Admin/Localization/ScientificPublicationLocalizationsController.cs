using Microsoft.AspNetCore.Mvc;
using VictoryCenter.BLL.Commands.Admin.Localization.ScientificPublications.Create;
using VictoryCenter.BLL.Commands.Admin.Localization.ScientificPublications.Delete;
using VictoryCenter.BLL.Commands.Admin.Localization.ScientificPublications.Update;
using VictoryCenter.BLL.DTOs.Admin.Localization.ScientificPublications;
using VictoryCenter.BLL.Queries.Admin.Localization.ScientificPublications.GetByEntityId;
using VictoryCenter.BLL.Queries.Admin.Localization.ScientificPublications.GetByLanguageId;
using VictoryCenter.WebAPI.Controllers.Common;

namespace VictoryCenter.WebAPI.Controllers.Admin.Localization;

public class ScientificPublicationLocalizationsController : AuthorizedApiController
{
    [HttpGet("admin/entityId/{id:long}")]
    [ProducesResponseType(typeof(List<ScientificPublicationLocalizationDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetByEntityId(long id)
    {
        return HandleResult(await Mediator.Send(new GetScientificPublicationLocalizationsByEntityIdQuery(id)));
    }

    [HttpGet("admin/languageId/{id:long}")]
    [ProducesResponseType(typeof(List<ScientificPublicationLocalizationDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetByLanguageId(long id)
    {
        return HandleResult(await Mediator.Send(new GetScientificPublicationLocalizationsByLanguageIdQuery(id)));
    }

    [HttpPost]
    [ProducesResponseType(typeof(ScientificPublicationLocalizationDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Create([FromBody] CreateScientificPublicationLocalizationDto localization)
    {
        return HandleResult(await Mediator.Send(new CreateScientificPublicationLocalizationCommand(localization)));
    }

    [HttpPut("{entityId:long}/{languageId:long}")]
    [ProducesResponseType(typeof(ScientificPublicationLocalizationDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(
        long entityId,
        long languageId,
        [FromBody] UpdateScientificPublicationLocalizationDto localization)
    {
        return HandleResult(await Mediator.Send(
            new UpdateScientificPublicationLocalizationCommand(entityId, languageId, localization)));
    }

    [HttpDelete("{entityId:long}/{languageId:long}")]
    [ProducesResponseType(typeof(DeleteScientificPublicationLocalizationDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(long entityId, long languageId)
    {
        return HandleResult(await Mediator.Send(new DeleteScientificPublicationLocalizationCommand(entityId, languageId)));
    }
}

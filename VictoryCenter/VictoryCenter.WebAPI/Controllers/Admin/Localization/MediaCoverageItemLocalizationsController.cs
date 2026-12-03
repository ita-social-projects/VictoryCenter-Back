using Microsoft.AspNetCore.Mvc;
using VictoryCenter.BLL.Commands.Admin.Localization.MediaCoverageItems.Create;
using VictoryCenter.BLL.Commands.Admin.Localization.MediaCoverageItems.Delete;
using VictoryCenter.BLL.Commands.Admin.Localization.MediaCoverageItems.Update;
using VictoryCenter.BLL.DTOs.Admin.Localization.MediaCoverageItems;
using VictoryCenter.BLL.Queries.Admin.Localization.MediaCoverageItems.GetByEntityId;
using VictoryCenter.WebAPI.Controllers.Common;

namespace VictoryCenter.WebAPI.Controllers.Admin.Localization;

public class MediaCoverageItemLocalizationsController : AuthorizedApiController
{
    [HttpGet("entityId/{entityId:long}")]
    [ProducesResponseType(typeof(List<MediaCoverageItemLocalizationDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetByEntityId(long entityId)
    {
        return HandleResult(await Mediator.Send(new GetMediaCoverageItemLocalizationsByEntityIdQuery(entityId)));
    }

    [HttpPost]
    [ProducesResponseType(typeof(MediaCoverageItemLocalizationDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Create([FromBody] CreateMediaCoverageItemLocalizationDto localization)
    {
        return HandleResult(await Mediator.Send(new CreateMediaCoverageItemLocalizationCommand(localization)));
    }

    [HttpPut("{entityId:long}/{languageId:long}")]
    [ProducesResponseType(typeof(MediaCoverageItemLocalizationDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(
        long entityId,
        long languageId,
        [FromBody] UpdateMediaCoverageItemLocalizationDto localization)
    {
        return HandleResult(await Mediator.Send(
            new UpdateMediaCoverageItemLocalizationCommand(entityId, languageId, localization)));
    }

    [HttpDelete("{entityId:long}/{languageId:long}")]
    [ProducesResponseType(typeof(DeleteMediaCoverageItemLocalizationDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(long entityId, long languageId)
    {
        return HandleResult(await Mediator.Send(new DeleteMediaCoverageItemLocalizationCommand(entityId, languageId)));
    }
}

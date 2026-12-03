using Microsoft.AspNetCore.Mvc;
using VictoryCenter.BLL.Constants;
using VictoryCenter.BLL.Commands.Admin.Localization.TeamCategories.Create;
using VictoryCenter.BLL.Commands.Admin.Localization.TeamCategories.Delete;
using VictoryCenter.BLL.Commands.Admin.Localization.TeamCategories.Update;
using VictoryCenter.BLL.DTOs.Admin.Localization.TeamCategories;
using VictoryCenter.WebAPI.Filters;
using VictoryCenter.BLL.Queries.Admin.Localization.TeamCategories.GetByEntityId;
using VictoryCenter.BLL.Queries.Admin.Localization.TeamCategories.GetByLanguageId;
using VictoryCenter.WebAPI.Controllers.Common;

namespace VictoryCenter.WebAPI.Controllers.Admin.Localization;

[RequireContentLock(ContentLockConstants.TeamCategoryResourceType)]
public class TeamCategoryLocalizationsController : AuthorizedApiController
{
    [HttpGet("admin/entityId/{id:long}")]
    [ProducesResponseType(typeof(List<TeamCategoryLocalizationDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetByEntityId(long id)
    {
        return HandleResult(await Mediator.Send(new GetTeamCategoryLocalizationByEntityIdQuery(id)));
    }

    [HttpGet("admin/languageId/{id:long}")]
    [ProducesResponseType(typeof(List<TeamCategoryLocalizationDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetByLanguageId(long id)
    {
        return HandleResult(await Mediator.Send(new GetTeamCategoryLocalizationByLanguageIdQuery(id)));
    }

    [HttpPost]
    [ProducesResponseType(typeof(TeamCategoryLocalizationDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CreateTeamCategoryLocalization([FromBody] CreateTeamCategoryLocalizationDto createTeamCategoryLocalizationDto)
    {
        return HandleResult(await Mediator.Send(new CreateTeamCategoryLocalizationCommand(createTeamCategoryLocalizationDto)));
    }

    [HttpPut("{entityId:long}/{languageId:long}")]
    [ProducesResponseType(typeof(TeamCategoryLocalizationDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateTeamCategoryLocalization(
        [FromBody] UpdateTeamCategoryLocalizationDto updateTeamCategoryLocalizationDto,
        [FromRoute(Name = "entityId")] long EntityId,
        [FromRoute(Name = "languageId")] long LanguageId)
    {
        return HandleResult(await Mediator.Send(new UpdateTeamCategoryLocalizationCommand(updateTeamCategoryLocalizationDto, EntityId, LanguageId)));
    }

    [HttpDelete("{entityId:long}/{languageId:long}")]
    [ProducesResponseType(typeof(DeleteTeamCategoryLocalizationDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteTeamCategoryLocalization(
        [FromRoute(Name = "entityId")] long EntityId,
        [FromRoute(Name = "languageId")] long LanguageId)
    {
        return HandleResult(await Mediator.Send(new DeleteTeamCategoryLocalizationCommand(EntityId, LanguageId)));
    }
}

using Microsoft.AspNetCore.Mvc;
using VictoryCenter.BLL.Constants;
using VictoryCenter.BLL.Commands.Admin.Localization.FaqQuestions.Create;
using VictoryCenter.BLL.Commands.Admin.Localization.FaqQuestions.Delete;
using VictoryCenter.BLL.Commands.Admin.Localization.FaqQuestions.Update;
using VictoryCenter.BLL.DTOs.Admin.Localization.FaqQuestions;
using VictoryCenter.WebAPI.Filters;
using VictoryCenter.BLL.Queries.Admin.Localization.FaqQuestions.GetByFaqQuestionId;
using VictoryCenter.BLL.Queries.Admin.Localization.FaqQuestions.GetByLanguageId;
using VictoryCenter.WebAPI.Controllers.Common;

namespace VictoryCenter.WebAPI.Controllers.Admin.Localization;

[RequireContentLock(ContentLockConstants.FaqQuestionResourceType)]
public class FaqQuestionLocalizationsController : AuthorizedApiController
{
    [HttpGet("admin/entityId/{id:long}")]
    [ProducesResponseType(typeof(IEnumerable<FaqQuestionLocalizationDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetByFaqQuestionId(long id)
    {
        return HandleResult(await Mediator.Send(new GetByFaqQuestionIdQuery(id)));
    }

    [HttpGet("admin/languageId/{id:long}")]
    [ProducesResponseType(typeof(IEnumerable<FaqQuestionLocalizationDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetByLanguageId(long id)
    {
        return HandleResult(await Mediator.Send(new GetByLanguageIdQuery(id)));
    }

    [HttpPost]
    [ProducesResponseType(typeof(FaqQuestionLocalizationDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CreateFaqQuestionLocalization([FromBody] CreateFaqQuestionLocalizationDto createFaqQuestionLocalizationDto)
    {
        return HandleResult(await Mediator.Send(new CreateFaqQuestionLocalizationCommand(createFaqQuestionLocalizationDto)));
    }

    [HttpPut("{entityId:long}/{languageId:long}")]
    [ProducesResponseType(typeof(FaqQuestionLocalizationDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateFaqQuestionLocalization(
        [FromBody] UpdateFaqQuestionLocalizationDto updateFaqQuestionLocalizationDto,
        [FromRoute(Name = "entityId")] long EntityId,
        [FromRoute(Name = "languageId")] long LanguageId)
    {
        return HandleResult(await Mediator.Send(new UpdateFaqQuestionLocalizationCommand(updateFaqQuestionLocalizationDto, EntityId, LanguageId)));
    }

    [HttpDelete("{entityId:long}/{languageId:long}")]
    [ProducesResponseType(typeof(DeleteFaqQuestionLocalizationDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteFaqQuestionLocalization(
        [FromRoute(Name = "entityId")] long EntityId,
        [FromRoute(Name = "languageId")] long LanguageId)
    {
        return HandleResult(await Mediator.Send(new DeleteFaqQuestionLocalizationCommand(EntityId, LanguageId)));
    }
}

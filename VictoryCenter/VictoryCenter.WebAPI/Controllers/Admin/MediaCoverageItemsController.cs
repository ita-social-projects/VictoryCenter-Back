using MediatR;
using Microsoft.AspNetCore.Mvc;
using VictoryCenter.BLL.Commands.Admin.MediaCoverageItems.Create;
using VictoryCenter.BLL.Commands.Admin.MediaCoverageItems.Delete;
using VictoryCenter.BLL.Commands.Admin.MediaCoverageItems.Reorder;
using VictoryCenter.BLL.Commands.Admin.MediaCoverageItems.Update;
using VictoryCenter.BLL.DTOs.Admin.MediaCoverageItems;
using VictoryCenter.BLL.Enums;
using VictoryCenter.BLL.Queries.Admin.MediaCoverageItems.GetAll;
using VictoryCenter.BLL.Queries.Admin.MediaCoverageItems.GetById;
using VictoryCenter.WebAPI.Controllers.Common;

namespace VictoryCenter.WebAPI.Controllers.Admin;

public class MediaCoverageItemsController : AuthorizedApiController
{
    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<MediaCoverageItemDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetMediaCoverageItems(
        [FromQuery] TranslationStatusFilter? translationStatusFilter = null)
    {
        return HandleResult(await Mediator.Send(new GetAllMediaCoverageItemsQuery(translationStatusFilter)));
    }

    [HttpGet("{id:long}")]
    [ProducesResponseType(typeof(MediaCoverageItemDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetMediaCoverageItemById(long id)
    {
        return HandleResult(await Mediator.Send(new GetMediaCoverageItemByIdQuery(id)));
    }

    [HttpPost]
    [ProducesResponseType(typeof(MediaCoverageItemDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> CreateMediaCoverageItem([FromBody] CreateMediaCoverageItemDto createDto)
    {
        return HandleResult(await Mediator.Send(new CreateMediaCoverageItemCommand(createDto)));
    }

    [HttpPut("{id:long}")]
    [ProducesResponseType(typeof(MediaCoverageItemDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> UpdateMediaCoverageItem([FromBody] UpdateMediaCoverageItemDto updateDto, long id)
    {
        return HandleResult(await Mediator.Send(new UpdateMediaCoverageItemCommand(updateDto, id)));
    }

    [HttpDelete("{id:long}")]
    [ProducesResponseType(typeof(long), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> DeleteMediaCoverageItem(long id)
    {
        return HandleResult(await Mediator.Send(new DeleteMediaCoverageItemCommand(id)));
    }

    [HttpPut("reorder")]
    [ProducesResponseType(typeof(Unit), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> ReorderMediaCoverageItems([FromBody] ReorderMediaCoverageItemsDto dto)
    {
        return HandleResult(await Mediator.Send(new ReorderMediaCoverageItemsCommand(dto)));
    }
}

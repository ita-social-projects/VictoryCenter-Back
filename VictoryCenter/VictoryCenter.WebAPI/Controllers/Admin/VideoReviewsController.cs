using Microsoft.AspNetCore.Mvc;
using VictoryCenter.BLL.Constants;
using VictoryCenter.BLL.Commands.Admin.VideoReviews.Create;
using VictoryCenter.BLL.Commands.Admin.VideoReviews.Delete;
using VictoryCenter.BLL.Commands.Admin.VideoReviews.Restore;
using VictoryCenter.BLL.Commands.Admin.VideoReviews.Update;
using VictoryCenter.BLL.DTOs.Admin.VideoReviews;
using VictoryCenter.BLL.Enums;
using VictoryCenter.BLL.Queries.Admin.VideoReviews.GetAll;
using VictoryCenter.BLL.Queries.Admin.VideoReviews.Search;
using VictoryCenter.BLL.DTOs.Common;
using VictoryCenter.WebAPI.Filters;
using VictoryCenter.WebAPI.Controllers.Common;
using VictoryCenter.BLL.Commands.Admin.VideoReviews.Reorder;

namespace VictoryCenter.WebAPI.Controllers.Admin;

[RequireContentLock(ContentLockConstants.VideoReviewResourceType)]
public class VideoReviewsController : AuthorizedApiController
{
    [HttpGet]
    [ProducesResponseType(typeof(List<VideoReviewDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(
        [FromQuery] bool archived = false,
        [FromQuery] TranslationStatusFilter? translationStatusFilter = null)
    {
        return HandleResult(await Mediator.Send(new GetAllVideoReviewsQuery(archived, translationStatusFilter)));
    }

    [HttpGet("search")]
    [ProducesResponseType(typeof(PaginationResult<VideoReviewDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Search([FromQuery] SearchVideoReviewDto searchDto)
    {
        return HandleResult(await Mediator.Send(new SearchVideoReviewQuery(searchDto)));
    }

    [HttpPost]
    [ProducesResponseType(typeof(VideoReviewDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Create([FromBody] CreateVideoReviewDto videoReview)
    {
        return HandleResult(await Mediator.Send(new CreateVideoReviewCommand(videoReview)));
    }

    [HttpPut("{id:long}")]
    [ProducesResponseType(typeof(VideoReviewDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(long id, [FromBody] UpdateVideoReviewDto videoReview)
    {
        return HandleResult(await Mediator.Send(new UpdateVideoReviewCommand(id, videoReview)));
    }

    [HttpDelete("{id:long}")]
    [ProducesResponseType(typeof(long), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(long id)
    {
        return HandleResult(await Mediator.Send(new DeleteVideoReviewCommand(id)));
    }

    [HttpPost("{id:long}/restore")]
    [ProducesResponseType(typeof(long), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Restore(long id)
    {
        return HandleResult(await Mediator.Send(new RestoreVideoReviewCommand(id)));
    }

    [HttpPut("reorder")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> ReorderVideoReviews([FromBody] ReorderVideoReviewsDto dto)
    {
        return HandleResult(await Mediator.Send(new ReorderVideoReviewsCommand(dto)));
    }
}

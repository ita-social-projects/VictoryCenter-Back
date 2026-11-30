using Microsoft.AspNetCore.Mvc;
using VictoryCenter.BLL.Constants;
using VictoryCenter.BLL.Commands.Admin.FeedbackHistories.Create;
using VictoryCenter.BLL.Commands.Admin.FeedbackHistories.Delete;
using VictoryCenter.BLL.Commands.Admin.FeedbackHistories.Update;
using VictoryCenter.BLL.DTOs.Admin.FeedbackHistories;
using VictoryCenter.BLL.DTOs.Common;
using VictoryCenter.BLL.Enums;
using VictoryCenter.BLL.Queries.Admin.FeedbackHistories.GetAll;
using VictoryCenter.BLL.Queries.Admin.FeedbackHistories.Search;
using VictoryCenter.WebAPI.Filters;
using VictoryCenter.WebAPI.Controllers.Common;
using VictoryCenter.BLL.Commands.Admin.FeedbackHistories.Reorder;

namespace VictoryCenter.WebAPI.Controllers.Admin;

[RequireContentLock(ContentLockConstants.FeedbackHistoryResourceType)]
public class FeedbackHistoriesController : AuthorizedApiController
{
    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<FeedbackHistoryDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetFeedbackHistories([FromQuery] TranslationStatusFilter? translationStatusFilter = null)
    {
        return HandleResult(await Mediator.Send(new GetAllFeedbackHistoriesQuery(translationStatusFilter)));
    }

    [HttpGet("search")]
    [ProducesResponseType(typeof(PaginationResult<FeedbackHistoryDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> SearchFeedbackHistories([FromQuery] SearchFeedbackHistoryDto searchDto)
    {
        return HandleResult(await Mediator.Send(new SearchFeedbackHistoryQuery(searchDto)));
    }

    [HttpPost]
    [ProducesResponseType(typeof(FeedbackHistoryDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CreateFeedbackHistory([FromBody] CreateFeedbackHistoryDto createFeedbackHistoryDto)
    {
        return HandleResult(await Mediator.Send(new CreateFeedbackHistoryCommand(createFeedbackHistoryDto)));
    }

    [HttpPut("{id:long}")]
    [ProducesResponseType(typeof(FeedbackHistoryDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> UpdateFeedbackHistory([FromBody] UpdateFeedbackHistoryDto updateFeedbackHistoryDto, long id)
    {
        return HandleResult(await Mediator.Send(new UpdateFeedbackHistoryCommand(updateFeedbackHistoryDto, id)));
    }

    [HttpDelete("{id:long}")]
    [ProducesResponseType(typeof(long), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> DeleteFeedbackHistory(long id)
    {
        return HandleResult(await Mediator.Send(new DeleteFeedbackHistoryCommand(id)));
    }

    [HttpPut("reorder")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> ReorderFeedbackHistories([FromBody] ReorderFeedbackHistoriesDto dto)
    {
        return HandleResult(await Mediator.Send(new ReorderFeedbackHistoriesCommand(dto)));
    }
}

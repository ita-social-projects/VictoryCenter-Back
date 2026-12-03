using Microsoft.AspNetCore.Mvc;
using VictoryCenter.BLL.Constants;
using VictoryCenter.BLL.Commands.Admin.FaqQuestions.Create;
using VictoryCenter.BLL.Commands.Admin.FaqQuestions.Delete;
using VictoryCenter.BLL.Commands.Admin.FaqQuestions.Reorder;
using VictoryCenter.BLL.Commands.Admin.FaqQuestions.Update;
using VictoryCenter.BLL.DTOs.Admin.FaqQuestions;
using VictoryCenter.BLL.DTOs.Admin.VisitorPages;
using VictoryCenter.BLL.DTOs.Common;
using VictoryCenter.BLL.Queries.Admin.FaqQuestions.GetByFilters;
using VictoryCenter.BLL.Queries.Admin.FaqQuestions.GetById;
using VictoryCenter.BLL.Queries.Admin.FaqQuestions.Search;
using VictoryCenter.BLL.Queries.Admin.VisitorPages.GetAll;
using VictoryCenter.WebAPI.Filters;
using VictoryCenter.WebAPI.Controllers.Common;

namespace VictoryCenter.WebAPI.Controllers.Admin;

[RequireContentLock(ContentLockConstants.FaqQuestionResourceType)]
public class FaqController : AuthorizedApiController
{
    [HttpGet("pages")]
    [ProducesResponseType(typeof(List<VisitorPageDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAllVisitorPages()
    {
        return HandleResult(await Mediator.Send(new GetAllVisitorPagesQuery()));
    }

    [HttpGet]
    [ProducesResponseType(typeof(PaginationResult<FaqQuestionDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetFilteredQuestions([FromQuery] FaqQuestionsFilterDto faqQuestionsFilterDto)
    {
        return HandleResult(await Mediator.Send(new GetFaqQuestionsByFiltersQuery(faqQuestionsFilterDto)));
    }

    [HttpGet("{id:long}")]
    [ProducesResponseType(typeof(FaqQuestionDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetQuestionById([FromRoute] long id)
    {
        return HandleResult(await Mediator.Send(new GetFaqQuestionByIdQuery(id)));
    }

    [HttpPost]
    [ProducesResponseType(typeof(FaqQuestionDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CreateQuestion([FromBody] CreateFaqQuestionDto createFaqQuestionDto)
    {
        return HandleResult(await Mediator.Send(new CreateFaqQuestionCommand(createFaqQuestionDto)));
    }

    [HttpDelete("{id:long}")]
    [ProducesResponseType(typeof(long), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteQuestion([FromRoute] long id)
    {
        return HandleResult(await Mediator.Send(new DeleteFaqQuestionCommand(id)));
    }

    [HttpPut("{id:long}")]
    [ProducesResponseType(typeof(FaqQuestionDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateQuestion(
        [FromBody] UpdateFaqQuestionDto updateFaqQuestionDto,
        [FromRoute] long id)
    {
        return HandleResult(await Mediator.Send(new UpdateFaqQuestionCommand(updateFaqQuestionDto, id)));
    }

    [HttpGet("search")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(PaginationResult<FaqQuestionDto>))]
    public async Task<IActionResult> SearchQuestion([FromQuery] SearchFaqQuestionDto searchHFaqQuestionDto)
    {
        return HandleResult(await Mediator.Send(new SearchFaqQuestionQuery(searchHFaqQuestionDto)));
    }

    [HttpPut("reorder")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ReorderQuestions([FromBody] ReorderFaqQuestionsDto reorderFaqQuestionsDto)
    {
        return HandleResult(await Mediator.Send(new ReorderFaqQuestionsCommand(reorderFaqQuestionsDto)));
    }
}

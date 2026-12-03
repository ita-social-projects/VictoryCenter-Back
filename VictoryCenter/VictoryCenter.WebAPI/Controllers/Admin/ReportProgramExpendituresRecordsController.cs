using MediatR;
using Microsoft.AspNetCore.Mvc;
using VictoryCenter.BLL.Constants;
using VictoryCenter.BLL.Commands.Admin.ReportProgramExpendituresRecords.BatchSave;
using VictoryCenter.BLL.Commands.Admin.ReportProgramExpendituresRecords.BulkDelete;
using VictoryCenter.BLL.Commands.Admin.ReportProgramExpendituresRecords.Create;
using VictoryCenter.BLL.Commands.Admin.ReportProgramExpendituresRecords.Delete;
using VictoryCenter.BLL.Commands.Admin.ReportProgramExpendituresRecords.Update;
using VictoryCenter.BLL.DTOs.Admin.ReportProgramExpendituresRecords;
using VictoryCenter.BLL.Queries.Admin.ReportProgramExpendituresRecords.GetAll;
using VictoryCenter.BLL.Queries.Admin.ReportProgramExpendituresRecords.GetSummary;
using VictoryCenter.WebAPI.Filters;
using VictoryCenter.WebAPI.Controllers.Common;

namespace VictoryCenter.WebAPI.Controllers.Admin;

[RequireContentLock(ContentLockConstants.ReportDataResourceType)]
public class ReportProgramExpendituresRecordsController : AuthorizedApiController
{
    [HttpPost]
    [ProducesResponseType(typeof(ReportProgramExpendituresRecordDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CreateReportProgramExpendituresRecordAsync(
        CreateReportProgramExpendituresRecordDto createReportProgramExpendituresRecordDto)
    {
        return HandleResult(await Mediator.Send(
            new CreateReportProgramExpendituresRecordCommand(createReportProgramExpendituresRecordDto)));
    }

    [HttpPut("{id:long}")]
    [ProducesResponseType(typeof(ReportProgramExpendituresRecordDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateReportProgramExpendituresRecordAsync(
        [FromRoute] long id,
        [FromBody] UpdateReportProgramExpendituresRecordDto updateReportProgramExpendituresRecordDto)
    {
        return HandleResult(await Mediator.Send(
            new UpdateReportProgramExpendituresRecordCommand(id, updateReportProgramExpendituresRecordDto)));
    }

    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<ReportProgramExpendituresRecordDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetAllReportProgramExpendituresRecordsAsync(
        [FromQuery] IEnumerable<long>? hippotherapyProgramCategoryIds = null)
    {
        return HandleResult(await Mediator.Send(
            new GetAllReportProgramExpendituresRecordsQuery(hippotherapyProgramCategoryIds)));
    }

    [HttpGet("summary")]
    [ProducesResponseType(typeof(ReportProgramExpendituresSummaryDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetReportProgramExpendituresSummaryAsync()
    {
        return HandleResult(await Mediator.Send(new GetReportProgramExpendituresSummaryQuery()));
    }

    [HttpPost("bulk-delete")]
    [ProducesResponseType(typeof(long[]), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> BulkDeleteReportProgramExpendituresRecordsAsync([FromBody] IEnumerable<long> ids)
    {
        return HandleResult(await Mediator.Send(new BulkDeleteReportProgramExpendituresRecordCommand(ids)));
    }

    [HttpDelete("{id:long}")]
    [ProducesResponseType(typeof(long), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> DeleteReportProgramExpendituresRecordAsync([FromRoute] long id)
    {
        return HandleResult(await Mediator.Send(new DeleteReportProgramExpendituresRecordCommand(id)));
    }

    [HttpPost("batch-save")]
    [ProducesResponseType(typeof(Unit), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> BatchSaveReportProgramExpendituresRecords(
        [FromBody] BatchSaveReportProgramExpendituresRecordsDto batchSaveReportProgramExpendituresRecordsDto)
    {
        return HandleResult(await Mediator.Send(
            new BatchSaveReportProgramExpendituresRecordCommand(batchSaveReportProgramExpendituresRecordsDto)));
    }
}

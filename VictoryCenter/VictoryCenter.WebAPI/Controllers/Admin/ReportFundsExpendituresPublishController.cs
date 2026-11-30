using Microsoft.AspNetCore.Mvc;
using VictoryCenter.BLL.Constants;
using VictoryCenter.BLL.Commands.Admin.ReportFundsExpenditures.Cancel;
using VictoryCenter.BLL.Commands.Admin.ReportFundsExpenditures.Publish;
using VictoryCenter.WebAPI.Filters;
using VictoryCenter.WebAPI.Controllers.Common;

namespace VictoryCenter.WebAPI.Controllers.Admin;

[Route("api/admin/report-funds-expenditures")]
[RequireContentLock(ContentLockConstants.ReportDataResourceType)]
public class ReportFundsExpendituresPublishController : AuthorizedApiController
{
    [HttpPost("publish")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Publish()
    {
        return HandleResult(await Mediator.Send(new PublishReportFundsExpendituresCommand()));
    }

    [HttpPost("cancel")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Cancel()
    {
        return HandleResult(await Mediator.Send(new CancelReportFundsExpendituresCommand()));
    }
}

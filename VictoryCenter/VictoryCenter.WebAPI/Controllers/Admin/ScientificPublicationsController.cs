using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using VictoryCenter.BLL.Commands.Admin.ScientificPublications.Create;
using VictoryCenter.BLL.Commands.Admin.ScientificPublications.Delete;
using VictoryCenter.BLL.Commands.Admin.ScientificPublications.Reorder;
using VictoryCenter.BLL.Commands.Admin.ScientificPublications.Update;
using VictoryCenter.BLL.Commands.Admin.ScientificPublications.UpdateStatus;
using VictoryCenter.BLL.DTOs.Admin.ScientificPublications;
using VictoryCenter.BLL.Enums;
using VictoryCenter.BLL.Queries.Admin.ScientificPublications.GetAll;
using VictoryCenter.BLL.Queries.Admin.ScientificPublications.GetById;
using VictoryCenter.BLL.Queries.Admin.ScientificPublications.GetFile;
using VictoryCenter.WebAPI.Controllers.Common;
using VictoryCenter.WebAPI.Extensions;

namespace VictoryCenter.WebAPI.Controllers.Admin;

public class ScientificPublicationsController : AuthorizedApiController
{
    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<ScientificPublicationDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetScientificPublications(
        [FromQuery] TranslationStatusFilter? translationStatusFilter = null)
    {
        return HandleResult(await Mediator.Send(new GetAllScientificPublicationsQuery(translationStatusFilter)));
    }

    [HttpGet("{id:long}")]
    [ProducesResponseType(typeof(ScientificPublicationDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetScientificPublicationById(long id)
    {
        return HandleResult(await Mediator.Send(new GetScientificPublicationByIdQuery(id)));
    }

    [HttpGet("admin/{id:long}/file")]
    [Produces("application/pdf")]
    [EnableRateLimiting(RateLimitingPolicyNameConstants.FileDownload)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetScientificPublicationFile(long id)
    {
        var result = await Mediator.Send(new GetScientificPublicationFileQuery(id));

        return result.IsSuccess
            ? File(result.Value.Content, "application/pdf", fileDownloadName: null)
            : HandleResult(result);
    }

    [HttpPost]
    [Consumes("multipart/form-data")]
    [ProducesResponseType(typeof(ScientificPublicationDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> CreateScientificPublication([FromForm] CreateScientificPublicationDto createDto)
    {
        return HandleResult(await Mediator.Send(new CreateScientificPublicationCommand(createDto)));
    }

    [HttpPut("{id:long}")]
    [Consumes("multipart/form-data")]
    [ProducesResponseType(typeof(ScientificPublicationDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> UpdateScientificPublication(
        long id,
        [FromForm] UpdateScientificPublicationDto updateDto)
    {
        return HandleResult(await Mediator.Send(new UpdateScientificPublicationCommand(updateDto, id)));
    }

    [HttpPut("{id:long}/status")]
    [ProducesResponseType(typeof(ScientificPublicationDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> UpdateScientificPublicationStatus(
        long id,
        [FromBody] UpdateScientificPublicationStatusDto statusDto)
    {
        return HandleResult(await Mediator.Send(new UpdateScientificPublicationStatusCommand(id, statusDto)));
    }

    [HttpDelete("{id:long}")]
    [ProducesResponseType(typeof(long), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> DeleteScientificPublication(long id)
    {
        return HandleResult(await Mediator.Send(new DeleteScientificPublicationCommand(id)));
    }

    [HttpPut("reorder")]
    [ProducesResponseType(typeof(Unit), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> ReorderScientificPublications([FromBody] ReorderScientificPublicationsDto dto)
    {
        return HandleResult(await Mediator.Send(new ReorderScientificPublicationsCommand(dto)));
    }
}

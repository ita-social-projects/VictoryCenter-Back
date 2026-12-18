using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using VictoryCenter.BLL.DTOs.Public.ScientificPublications;
using VictoryCenter.BLL.Queries.Admin.ScientificPublications.GetFile;
using VictoryCenter.BLL.Queries.Public.ScientificPublications.GetPublished;
using VictoryCenter.WebAPI.Controllers.Common;
using VictoryCenter.WebAPI.Extensions;

namespace VictoryCenter.WebAPI.Controllers.Public;

public class ScientificPublicationsController : PublicApiController
{
    [HttpGet("published")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(List<PublishedScientificPublicationDto>))]
    public async Task<IActionResult> GetPublishedScientificPublications([FromQuery] long? languageId = null)
    {
        return HandleResult(await Mediator.Send(new GetPublishedScientificPublicationsQuery(languageId)));
    }

    [HttpGet("{id:long}/file")]
    [EnableRateLimiting(RateLimitingPolicyNameConstants.FileDownload)]
    [ProducesResponseType(typeof(FileStreamResult), StatusCodes.Status200OK, "application/pdf")]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status429TooManyRequests, "application/problem+json")]
    public async Task<IActionResult> GetScientificPublicationFile(long id)
    {
        var result = await Mediator.Send(new GetScientificPublicationFileQuery(id, PublishedOnly: true));

        return result.IsSuccess
            ? File(result.Value.Content, "application/pdf", fileDownloadName: null)
            : HandleResult(result);
    }
}

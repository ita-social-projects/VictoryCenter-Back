using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using VictoryCenter.BLL.Constants;
using VictoryCenter.BLL.Commands.Admin.Images.Create;
using VictoryCenter.BLL.Commands.Admin.Images.Delete;
using VictoryCenter.BLL.Commands.Admin.Images.Update;
using VictoryCenter.BLL.DTOs.Admin.Images;
using VictoryCenter.BLL.Queries.Admin.Images.GetById;
using VictoryCenter.BLL.Queries.Admin.Images.GetByName;
using VictoryCenter.WebAPI.Controllers.Common;
using VictoryCenter.WebAPI.Extensions;

namespace VictoryCenter.WebAPI.Controllers.Admin;

[VictoryCenter.WebAPI.Filters.RequireContentLock(VictoryCenter.BLL.Constants.ContentLockConstants.ImageResourceType)]
public class ImageController : AuthorizedApiController
{
    [HttpPost]
    [RequestSizeLimit(ImageConstants.MaxImageUploadRequestSizeInBytes)]
    [EnableRateLimiting(RateLimitingPolicyNameConstants.ImageUpload)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult> CreateImage([FromBody] CreateImageDto request)
    {
        return HandleResult(await Mediator.Send(new CreateImageCommand(request)));
    }

    [HttpGet("by-name/{name}")]
    public async Task<ActionResult> GetImage(string name)
    {
        return HandleResult(await Mediator.Send(new GetImageByNameQuery(name)));
    }

    [HttpGet("{id}")]
    public async Task<ActionResult> GetImage(long id)
    {
        return HandleResult(await Mediator.Send(new GetImageByIdQuery(id)));
    }

    [HttpPut("{id}")]
    [RequestSizeLimit(ImageConstants.MaxImageUploadRequestSizeInBytes)]
    [EnableRateLimiting(RateLimitingPolicyNameConstants.ImageUpload)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult> UpdateImage(long id, [FromBody] UpdateImageDto request)
    {
        return HandleResult(await Mediator.Send(new UpdateImageCommand(request, id)));
    }

    [HttpDelete("{id:long}")]
    public async Task<IActionResult> DeleteImage(long id)
    {
        return HandleResult(await Mediator.Send(new DeleteImageCommand(id)));
    }
}

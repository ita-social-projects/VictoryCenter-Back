using Microsoft.AspNetCore.Mvc;
using VictoryCenter.BLL.Constants;
using VictoryCenter.BLL.Commands.Admin.CompanyProfile.Create;
using VictoryCenter.BLL.Commands.Admin.CompanyProfile.Update;
using VictoryCenter.BLL.DTOs.Admin.CompanyProfiles;
using VictoryCenter.WebAPI.Filters;
using VictoryCenter.BLL.Queries.Admin.CompanyProfile.Get;
using VictoryCenter.WebAPI.Controllers.Common;

namespace VictoryCenter.WebAPI.Controllers.Admin;

[RequireContentLock(ContentLockConstants.CompanyProfileResourceType)]
public class CompanyProfileController : AuthorizedApiController
{
    [HttpGet("admin")]
    [ProducesResponseType(typeof(CompanyProfileDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetCompanyProfile()
    {
        return HandleResult(await Mediator.Send(new GetCompanyProfileQuery()));
    }

    [HttpPost]
    [ProducesResponseType(typeof(CompanyProfileDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CreateCompanyProfile([FromBody] CreateCompanyProfileDto createCompanyProfileDto)
    {
        return HandleResult(await Mediator.Send(new CreateCompanyProfileCommand(createCompanyProfileDto)));
    }

    [HttpPut]
    [ProducesResponseType(typeof(CompanyProfileDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateCompanyProfile([FromBody] UpdateCompanyProfileDto updateCompanyProfileDto)
    {
        return HandleResult(await Mediator.Send(new UpdateCompanyProfileCommand(updateCompanyProfileDto)));
    }
}
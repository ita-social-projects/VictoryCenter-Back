using Microsoft.AspNetCore.Mvc;
using VictoryCenter.BLL.DTOs.Admin.HistorySection;
using VictoryCenter.BLL.Queries.Public.HistorySections.GetAll;
using VictoryCenter.DAL.Enums;
using VictoryCenter.WebAPI.Controllers.Common;
using VictoryCenter.WebAPI.Filters;

namespace VictoryCenter.WebAPI.Controllers.Public;

[RequireVisibleSection(PublicSection.History)]
public class HistoryController : PublicApiController
{
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(List<HistorySectionDto>))]
    public async Task<IActionResult> GetSections()
    {
        return HandleResult(await Mediator.Send(new GetAllHistorySectionsQuery()));
    }
}

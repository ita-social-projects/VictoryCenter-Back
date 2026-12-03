using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Query;
using VictoryCenter.BLL.DTOs.Admin.CompanyProfileRequisites;

namespace VictoryCenter.BLL.Helpers;

public static class CompanyProfileHelper
{
    public static IIncludableQueryable<DAL.Entities.CompanyProfile, object> IncludeFullGraph(
        IQueryable<DAL.Entities.CompanyProfile> query)
    {
        return query
            .Include(p => p.Contact)
                .ThenInclude(c => c.Localizations)
                .ThenInclude(l => l.Language)
            .Include(p => p.Requisite)
                .ThenInclude(r => r.Localizations)
                .ThenInclude(l => l.Language)
            .Include(p => p.SocialLinks);
    }

    public static CompanyProfileRequisiteDto CreateEmptyRequisites()
    {
        return new CompanyProfileRequisiteDto
        {
            Recipient = string.Empty,
            Edrpou = string.Empty,
            Address = string.Empty,
            Localizations = []
        };
    }
}

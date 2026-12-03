using VictoryCenter.BLL.DTOs.Admin.CompanyProfileRequisites;
using VictoryCenter.BLL.DTOs.Admin.SocialLinks;

namespace VictoryCenter.BLL.DTOs.Public.CompanyProfile;

public record PublicCompanyProfileDto
{
    public PublicCompanyProfileContactsDto Contacts { get; init; } = new();

    public CompanyProfileRequisiteDto Requisites { get; init; } = null!;

    public List<SocialLinkDto> SocialLinks { get; init; } = [];
}

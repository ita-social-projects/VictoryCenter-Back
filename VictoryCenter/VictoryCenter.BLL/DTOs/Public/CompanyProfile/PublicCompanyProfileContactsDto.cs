using VictoryCenter.BLL.DTOs.Admin.Localization.CompanyProfile;

namespace VictoryCenter.BLL.DTOs.Public.CompanyProfile;

public record PublicCompanyProfileContactsDto
{
    public string Address { get; init; } = string.Empty;

    public string Email { get; init; } = string.Empty;

    public string CorrespondenceEmail { get; init; } = string.Empty;

    public string Motto { get; init; } = string.Empty;

    public List<CompanyProfileContactLocalizationDto> Localizations { get; init; } = [];
}

using VictoryCenter.BLL.DTOs.Common;
using VictoryCenter.DAL.Enums;

namespace VictoryCenter.BLL.DTOs.Admin.Localization.MediaCoverageItems;

public record MediaCoverageItemLocalizationDto
{
    public long EntityId { get; init; }
    public LocalizationInfoDto Language { get; init; } = null!;
    public string AltText { get; init; } = null!;
    public TranslationStatus TranslationStatus { get; init; }
}

using VictoryCenter.BLL.DTOs.Common;
using VictoryCenter.DAL.Enums;

namespace VictoryCenter.BLL.DTOs.Admin.BlockTitles;

public record BlockTitleLocalizationDto
{
    public LocalizationInfoDto Language { get; init; } = null!;
    public string Title { get; init; } = null!;
    public TranslationStatus TranslationStatus { get; init; }
}

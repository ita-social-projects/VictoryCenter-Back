namespace VictoryCenter.BLL.DTOs.Admin.Localization.MediaCoverageItems;

public record CreateMediaCoverageItemLocalizationDto
{
    public long EntityId { get; init; }
    public long LanguageId { get; init; }
    public string AltText { get; init; } = null!;
}

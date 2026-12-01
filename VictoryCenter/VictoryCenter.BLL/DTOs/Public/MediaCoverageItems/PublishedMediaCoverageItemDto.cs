using VictoryCenter.BLL.DTOs.Admin.Localization.MediaCoverageItems;
using VictoryCenter.BLL.DTOs.Common;

namespace VictoryCenter.BLL.DTOs.Public.MediaCoverageItems;

public record PublishedMediaCoverageItemDto
{
    public long Id { get; init; }
    public ImageDto Image { get; init; } = null!;
    public string ExternalUrl { get; init; } = null!;
    public string AltText { get; init; } = null!;
    public List<MediaCoverageItemLocalizationDto> Localizations { get; init; } = [];
}

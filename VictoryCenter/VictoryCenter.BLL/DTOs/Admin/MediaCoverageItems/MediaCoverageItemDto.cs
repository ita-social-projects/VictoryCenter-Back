using VictoryCenter.BLL.DTOs.Admin.Localization.MediaCoverageItems;
using VictoryCenter.BLL.DTOs.Common;
using VictoryCenter.DAL.Enums;

namespace VictoryCenter.BLL.DTOs.Admin.MediaCoverageItems;

public record MediaCoverageItemDto
{
    public long Id { get; init; }
    public ImageDto Image { get; init; } = null!;
    public string ExternalUrl { get; init; } = null!;
    public string AltText { get; init; } = null!;
    public long Priority { get; init; }
    public Status Status { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset UpdatedAt { get; init; }
    public IEnumerable<MediaCoverageItemLocalizationDto> Localizations { get; init; } = [];
}

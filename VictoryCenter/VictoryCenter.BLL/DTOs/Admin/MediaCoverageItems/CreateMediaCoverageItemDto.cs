using VictoryCenter.DAL.Enums;

namespace VictoryCenter.BLL.DTOs.Admin.MediaCoverageItems;

public record CreateMediaCoverageItemDto
{
    public long ImageId { get; init; }
    public string ExternalUrl { get; init; } = null!;
    public string AltText { get; init; } = null!;
    public Status Status { get; init; }
}

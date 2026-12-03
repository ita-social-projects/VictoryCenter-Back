namespace VictoryCenter.BLL.DTOs.Admin.MediaCoverageItems;

public record ReorderMediaCoverageItemsDto
{
    public List<long> OrderedIds { get; init; } = [];
}

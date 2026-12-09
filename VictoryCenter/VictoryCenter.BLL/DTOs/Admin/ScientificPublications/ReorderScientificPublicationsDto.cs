namespace VictoryCenter.BLL.DTOs.Admin.ScientificPublications;

public record ReorderScientificPublicationsDto
{
    public List<long> OrderedIds { get; init; } = [];
}

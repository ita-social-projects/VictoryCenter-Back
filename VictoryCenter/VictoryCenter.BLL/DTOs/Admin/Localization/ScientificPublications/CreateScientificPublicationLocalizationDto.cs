namespace VictoryCenter.BLL.DTOs.Admin.Localization.ScientificPublications;

public record CreateScientificPublicationLocalizationDto
{
    public long EntityId { get; init; }
    public long LanguageId { get; init; }
    public string Title { get; init; } = null!;
    public string Description { get; init; } = null!;
}

namespace VictoryCenter.BLL.DTOs.Admin.Localization.ScientificPublications;

public record UpdateScientificPublicationLocalizationDto
{
    public string Title { get; init; } = null!;
    public string Description { get; init; } = null!;
}

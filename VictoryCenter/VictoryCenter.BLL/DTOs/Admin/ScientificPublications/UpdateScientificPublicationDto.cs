namespace VictoryCenter.BLL.DTOs.Admin.ScientificPublications;

public record UpdateScientificPublicationDto : CreateScientificPublicationDto
{
    public bool RemovePdf { get; init; }
}

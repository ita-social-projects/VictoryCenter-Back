using VictoryCenter.BLL.DTOs.Admin.Localization.ScientificPublications;

namespace VictoryCenter.BLL.DTOs.Public.ScientificPublications;

public record PublishedScientificPublicationDto
{
    public long Id { get; init; }
    public string Title { get; init; } = null!;
    public string Description { get; init; } = null!;
    public bool HasPdf { get; init; }
    public string? PdfFileName { get; init; }
    public long? PdfFileSizeBytes { get; init; }
    public string? PdfUrl { get; init; }
    public string? ExternalUrl { get; init; }
    public List<ScientificPublicationLocalizationDto> Localizations { get; init; } = [];
}

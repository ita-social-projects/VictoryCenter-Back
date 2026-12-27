using VictoryCenter.BLL.DTOs.Admin.Localization.ScientificPublications;
using VictoryCenter.DAL.Enums;

namespace VictoryCenter.BLL.DTOs.Admin.ScientificPublications;

public record ScientificPublicationDto
{
    public long Id { get; init; }
    public string Title { get; init; } = null!;
    public string Description { get; init; } = null!;
    public bool HasPdf { get; init; }
    public string? PdfFileName { get; init; }
    public long? PdfFileSizeBytes { get; init; }
    public string? PdfUrl { get; init; }
    public string? ExternalUrl { get; init; }
    public long Priority { get; init; }
    public Status Status { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset UpdatedAt { get; init; }
    public IEnumerable<ScientificPublicationLocalizationDto> Localizations { get; init; } = [];
}

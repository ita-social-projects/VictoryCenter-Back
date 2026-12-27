using VictoryCenter.DAL.Data.BaseEntity;
using VictoryCenter.DAL.Entities.Attributes;
using VictoryCenter.DAL.Entities.Interfaces;
using VictoryCenter.DAL.Entities.Localization;
using VictoryCenter.DAL.Enums;

namespace VictoryCenter.DAL.Entities;

[Auditable]
public class ScientificPublication : BaseEntity, IOrderableEntity, ITranslatedEntity<ScientificPublicationLocalization>
{
    [Audited]
    public string Title { get; set; } = null!;

    [Audited]
    public string Description { get; set; } = null!;

    [Audited]
    public string? PdfBlobName { get; set; }

    [Audited]
    public string? PdfFileName { get; set; }

    [Audited]
    public long? PdfFileSizeBytes { get; set; }

    [Audited]
    public string? ExternalUrl { get; set; }

    [Audited]
    public long Priority { get; set; }

    [Audited]
    public Status Status { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }

    public ICollection<ScientificPublicationLocalization> Localizations { get; set; } = [];
}

using VictoryCenter.DAL.Data.BaseEntity;
using VictoryCenter.DAL.Entities.Attributes;
using VictoryCenter.DAL.Entities.Interfaces;
using VictoryCenter.DAL.Entities.Localization;
using VictoryCenter.DAL.Enums;

namespace VictoryCenter.DAL.Entities;

[Auditable]
public class MediaCoverageItem : BaseEntity, IOrderableEntity, ITranslatedEntity<MediaCoverageItemLocalization>
{
    [Audited]
    public long ImageId { get; set; }

    public Image Image { get; set; } = null!;

    [Audited]
    public string ExternalUrl { get; set; } = null!;

    [Audited]
    public string AltText { get; set; } = null!;

    [Audited]
    public long Priority { get; set; }

    [Audited]
    public Status Status { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }

    public ICollection<MediaCoverageItemLocalization> Localizations { get; set; } = [];
}

using VictoryCenter.DAL.Data.BaseEntity;
using VictoryCenter.DAL.Entities.Attributes;
using VictoryCenter.DAL.Entities.Interfaces;
using VictoryCenter.DAL.Entities.Localization;
using VictoryCenter.DAL.Enums;

namespace VictoryCenter.DAL.Entities;

[Auditable]
public class Metric : BaseEntity, ITranslatedEntity<MetricLocalization>, IOrderableEntity
{
    /// <summary>
    /// Name of the shadow property that stores the kind of metrics created by this backend version.
    /// </summary>
    public const string KindValueProperty = "KindValue";

    [Audited]
    public long StatisticId { get; set; }

    public ImpactStatistics Statistics { get; set; } = null!;

    [Audited]
    public int Value { get; set; }

    [Audited]
    public string Name { get; set; } = null!;

    // Computed by the database, so it is saved only for new metrics, through KindValue.
    [Audited]
    public MetricKind Kind { get; set; }

    [Audited]
    public MetricPrefix? Prefix { get; set; }

    [Audited]
    public bool IsAutoSynced { get; set; }

    [Audited]
    public bool IsHidden { get; set; }

    [Audited]
    public long Priority { get; set; }

    public ICollection<MetricLocalization> Localizations { get; set; } = [];

    [System.ComponentModel.DataAnnotations.Timestamp]
    public byte[] RowVersion { get; set; } = [];
}

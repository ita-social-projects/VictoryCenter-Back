using VictoryCenter.DAL.Data.BaseEntity;
using VictoryCenter.DAL.Entities.Attributes;

namespace VictoryCenter.DAL.Entities;

[Auditable]
public class ReportProgramOutcomes : BaseEntity
{
    [Audited]
    public int? EventsConductedCount { get; set; }

    [Audited]
    public decimal? AvgDistressBefore { get; set; }

    [Audited]
    public decimal? AvgDistressAfter { get; set; }

    [Audited]
    public decimal? DistressChangePercent { get; set; }

    [Audited]
    public decimal? NpsPromotersPercent { get; set; }

    [Audited]
    public decimal? NpsPassivesPercent { get; set; }

    [Audited]
    public decimal? NpsDetractorsPercent { get; set; }

    [Audited]
    public decimal? NpsScore { get; set; }
}

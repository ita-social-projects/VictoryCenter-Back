namespace VictoryCenter.BLL.DTOs.Admin.ReportMediaSettings;

public record ProgramOutcomesDto
{
    public int? EventsConductedCount { get; init; }
    public decimal? AvgDistressBefore { get; init; }
    public decimal? AvgDistressAfter { get; init; }
    public decimal? DistressChangePercent { get; init; }
    public decimal? NpsPromotersPercent { get; init; }
    public decimal? NpsPassivesPercent { get; init; }
    public decimal? NpsDetractorsPercent { get; init; }
    public decimal? NpsScore { get; init; }
}

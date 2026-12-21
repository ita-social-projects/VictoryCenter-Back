namespace VictoryCenter.BLL.DTOs.Public.ReportFundsExpenditures;

public record PublishedReportOutcomesDto
{
    public int? EventsConducted { get; init; }
    public PublishedDistressDto Distress { get; init; } = new();
    public PublishedNpsDto Nps { get; init; } = new();
}

public record PublishedDistressDto
{
    public decimal? Before { get; init; }
    public decimal? After { get; init; }
    public decimal? ChangePercent { get; init; }
    public decimal ScaleMin { get; init; }
    public decimal ScaleMax { get; init; }
}

public record PublishedNpsDto
{
    public decimal? PromotersPercent { get; init; }
    public decimal? PassivesPercent { get; init; }
    public decimal? DetractorsPercent { get; init; }
    public decimal? Score { get; init; }
}

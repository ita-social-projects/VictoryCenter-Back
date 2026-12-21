namespace VictoryCenter.BLL.Constants;

public static class ReportProgramOutcomesConstants
{
    public static readonly long SingletonId = 1;

    // Must match HasPrecision in ReportProgramOutcomesConfig.
    public static readonly int MetricPrecision = 5;
    public static readonly int MetricScale = 1;
    public static readonly string MetricFormat = $"a number with up to {MetricScale} digit after the decimal separator";

    public static readonly int CountMinValue = 0;

    public static readonly decimal DistressScaleMin = 0m;
    public static readonly decimal DistressScaleMax = 10m;

    public static readonly decimal DistressChangePercentMin = -100m;
    public static readonly decimal DistressChangePercentMax = 999.9m;

    public static readonly decimal PercentMin = 0m;
    public static readonly decimal PercentMax = 100m;

    public static readonly decimal NpsScoreMin = -100m;
    public static readonly decimal NpsScoreMax = 100m;
}

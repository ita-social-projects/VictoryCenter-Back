using VictoryCenter.DAL.Constants;

namespace VictoryCenter.BLL.Constants;

public static class ReportProgramOutcomesConstants
{
    public static readonly long SingletonId = ReportProgramOutcomesDbConstants.SingletonId;

    public static readonly int MetricPrecision = ReportProgramOutcomesDbConstants.MetricPrecision;
    public static readonly int MetricScale = ReportProgramOutcomesDbConstants.MetricScale;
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

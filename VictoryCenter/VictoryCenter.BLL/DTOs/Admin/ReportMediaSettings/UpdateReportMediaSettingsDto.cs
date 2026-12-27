namespace VictoryCenter.BLL.DTOs.Admin.ReportMediaSettings;

public record UpdateReportMediaSettingsDto
{
    public UpdateCollectedFundsBlockDto CollectedFundsBlock { get; set; }
    public UpdateChangedLivesBlockDto ChangedLivesBlock { get; set; }

    // Null leaves the stored outcomes unchanged, so clients that do not send it keep working.
    public ProgramOutcomesDto? ProgramOutcomes { get; set; }
}

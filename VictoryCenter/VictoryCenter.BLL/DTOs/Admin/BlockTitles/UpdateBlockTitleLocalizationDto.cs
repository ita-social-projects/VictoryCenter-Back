namespace VictoryCenter.BLL.DTOs.Admin.BlockTitles;

public record UpdateBlockTitleLocalizationDto
{
    public long LanguageId { get; init; }
    public string Title { get; init; } = null!;
}

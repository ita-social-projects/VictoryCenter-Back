namespace VictoryCenter.BLL.DTOs.Admin.BlockTitles;

public record BlockTitleDto
{
    public long Id { get; init; }
    public string Key { get; init; } = null!;
    public string Title { get; init; } = null!;
    public List<BlockTitleLocalizationDto> Localizations { get; init; } = [];
}

namespace VictoryCenter.BLL.DTOs.Admin.BlockTitles;

public record UpdateBlockTitleDto
{
    public string Title { get; init; } = null!;
    public List<UpdateBlockTitleLocalizationDto> Localizations { get; init; } = [];
}

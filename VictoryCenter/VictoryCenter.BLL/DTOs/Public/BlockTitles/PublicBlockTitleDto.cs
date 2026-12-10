using VictoryCenter.BLL.DTOs.Admin.BlockTitles;

namespace VictoryCenter.BLL.DTOs.Public.BlockTitles;

public record PublicBlockTitleDto
{
    public string Key { get; init; } = null!;
    public string Title { get; init; } = null!;
    public List<BlockTitleLocalizationDto> Localizations { get; init; } = [];
}

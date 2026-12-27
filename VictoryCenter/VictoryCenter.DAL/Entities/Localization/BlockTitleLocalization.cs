using VictoryCenter.DAL.Entities.Attributes;

namespace VictoryCenter.DAL.Entities.Localization;

public class BlockTitleLocalization : LocalizationBase<BlockTitle>
{
    [Audited]
    public string Title { get; set; } = null!;
}

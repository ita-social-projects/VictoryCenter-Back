using VictoryCenter.DAL.Entities.Attributes;

namespace VictoryCenter.DAL.Entities.Localization;

public class MediaCoverageItemLocalization : LocalizationBase<MediaCoverageItem>
{
    [Audited]
    public string AltText { get; set; } = null!;
}

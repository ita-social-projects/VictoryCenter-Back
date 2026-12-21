using VictoryCenter.DAL.Data.BaseEntity;
using VictoryCenter.DAL.Entities.Attributes;
using VictoryCenter.DAL.Entities.Interfaces;
using VictoryCenter.DAL.Entities.Localization;

namespace VictoryCenter.DAL.Entities;

[Auditable]
public class BlockTitle : BaseEntity, ITranslatedEntity<BlockTitleLocalization>
{
    [Audited]
    public string Key { get; set; } = null!;

    [Audited]
    public string Title { get; set; } = null!;

    public Guid Version { get; set; }

    public ICollection<BlockTitleLocalization> Localizations { get; set; } = [];
}

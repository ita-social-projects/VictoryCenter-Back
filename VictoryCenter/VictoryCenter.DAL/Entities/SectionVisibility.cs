using VictoryCenter.DAL.Data.BaseEntity;
using VictoryCenter.DAL.Entities.Attributes;
using VictoryCenter.DAL.Enums;

namespace VictoryCenter.DAL.Entities;

[Auditable]
public class SectionVisibility : BaseEntity
{
    public PublicSection Section { get; set; }

    [Audited]
    public bool IsHidden { get; set; }
}

using VictoryCenter.DAL.Entities;
using VictoryCenter.DAL.Enums;
using VictoryCenter.DAL.Repositories.Interfaces.Base;

namespace VictoryCenter.DAL.Repositories.Interfaces.SectionVisibilities;

public interface ISectionVisibilitiesRepository : IRepositoryBase<SectionVisibility>
{
    Task<bool> IsHiddenAsync(PublicSection section, CancellationToken cancellationToken = default);
}

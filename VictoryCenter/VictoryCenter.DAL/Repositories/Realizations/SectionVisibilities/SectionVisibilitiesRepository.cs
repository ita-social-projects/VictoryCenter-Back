using Microsoft.EntityFrameworkCore;
using VictoryCenter.DAL.Data;
using VictoryCenter.DAL.Entities;
using VictoryCenter.DAL.Enums;
using VictoryCenter.DAL.Repositories.Interfaces.SectionVisibilities;
using VictoryCenter.DAL.Repositories.Realizations.Base;

namespace VictoryCenter.DAL.Repositories.Realizations.SectionVisibilities;

public class SectionVisibilitiesRepository : RepositoryBase<SectionVisibility>, ISectionVisibilitiesRepository
{
    public SectionVisibilitiesRepository(VictoryCenterDbContext context)
        : base(context)
    {
    }

    public Task<bool> IsHiddenAsync(PublicSection section, CancellationToken cancellationToken = default)
        => DbContext.SectionVisibilities
            .AsNoTracking()
            .AnyAsync(v => v.Section == section && v.IsHidden, cancellationToken);
}

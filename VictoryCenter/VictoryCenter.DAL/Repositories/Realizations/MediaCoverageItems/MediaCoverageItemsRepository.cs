using VictoryCenter.DAL.Data;
using VictoryCenter.DAL.Entities;
using VictoryCenter.DAL.Repositories.Interfaces.MediaCoverageItems;
using VictoryCenter.DAL.Repositories.Realizations.Base;

namespace VictoryCenter.DAL.Repositories.Realizations.MediaCoverageItems;

public class MediaCoverageItemsRepository : RepositoryBase<MediaCoverageItem>, IMediaCoverageItemsRepository
{
    public MediaCoverageItemsRepository(VictoryCenterDbContext context)
        : base(context)
    {
    }
}

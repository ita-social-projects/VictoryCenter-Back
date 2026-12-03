using VictoryCenter.DAL.Data;
using VictoryCenter.DAL.Entities.Localization;
using VictoryCenter.DAL.Repositories.Interfaces.Localization.MediaCoverageItems;
using VictoryCenter.DAL.Repositories.Realizations.Base;

namespace VictoryCenter.DAL.Repositories.Realizations.Localization.MediaCoverageItems;

public class MediaCoverageItemLocalizationsRepository
    : RepositoryBase<MediaCoverageItemLocalization>, IMediaCoverageItemLocalizationsRepository
{
    public MediaCoverageItemLocalizationsRepository(VictoryCenterDbContext context)
        : base(context)
    {
    }
}

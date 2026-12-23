using VictoryCenter.DAL.Data;
using VictoryCenter.DAL.Entities.Localization;
using VictoryCenter.DAL.Repositories.Interfaces.Localization.ScientificPublications;
using VictoryCenter.DAL.Repositories.Realizations.Base;

namespace VictoryCenter.DAL.Repositories.Realizations.Localization.ScientificPublications;

public class ScientificPublicationLocalizationsRepository
    : RepositoryBase<ScientificPublicationLocalization>, IScientificPublicationLocalizationsRepository
{
    public ScientificPublicationLocalizationsRepository(VictoryCenterDbContext context)
        : base(context)
    {
    }
}

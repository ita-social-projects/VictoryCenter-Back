using VictoryCenter.DAL.Data;
using VictoryCenter.DAL.Entities;
using VictoryCenter.DAL.Repositories.Interfaces.ScientificPublications;
using VictoryCenter.DAL.Repositories.Realizations.Base;

namespace VictoryCenter.DAL.Repositories.Realizations.ScientificPublications;

public class ScientificPublicationsRepository : RepositoryBase<ScientificPublication>, IScientificPublicationsRepository
{
    public ScientificPublicationsRepository(VictoryCenterDbContext context)
        : base(context)
    {
    }
}

using VictoryCenter.DAL.Data;
using VictoryCenter.DAL.Entities;
using VictoryCenter.DAL.Repositories.Interfaces.ReportMediaSettings;
using VictoryCenter.DAL.Repositories.Realizations.Base;

namespace VictoryCenter.DAL.Repositories.Realizations.ReportMediaSettings;

public class ReportProgramOutcomesRepository : RepositoryBase<ReportProgramOutcomes>, IReportProgramOutcomesRepository
{
    public ReportProgramOutcomesRepository(VictoryCenterDbContext context)
        : base(context)
    {
    }
}

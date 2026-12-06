using VictoryCenter.DAL.Data;
using VictoryCenter.DAL.Entities;
using VictoryCenter.DAL.Repositories.Interfaces.BlockTitles;
using VictoryCenter.DAL.Repositories.Realizations.Base;

namespace VictoryCenter.DAL.Repositories.Realizations.BlockTitles;

public class BlockTitlesRepository : RepositoryBase<BlockTitle>, IBlockTitlesRepository
{
    public BlockTitlesRepository(VictoryCenterDbContext context)
        : base(context)
    {
    }
}

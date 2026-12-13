using AutoMapper;
using FluentResults;
using MediatR;
using Microsoft.EntityFrameworkCore;
using VictoryCenter.BLL.DTOs.Admin.BlockTitles;
using VictoryCenter.DAL.Entities;
using VictoryCenter.DAL.Repositories.Interfaces.Base;
using VictoryCenter.DAL.Repositories.Options;

namespace VictoryCenter.BLL.Queries.Admin.BlockTitles.GetAll;

public class GetAllBlockTitlesHandler : IRequestHandler<GetAllBlockTitlesQuery, Result<List<BlockTitleDto>>>
{
    private readonly IMapper _mapper;
    private readonly IRepositoryWrapper _repositoryWrapper;

    public GetAllBlockTitlesHandler(IMapper mapper, IRepositoryWrapper repositoryWrapper)
    {
        _mapper = mapper;
        _repositoryWrapper = repositoryWrapper;
    }

    public async Task<Result<List<BlockTitleDto>>> Handle(
        GetAllBlockTitlesQuery request,
        CancellationToken cancellationToken)
    {
        var blockTitles = await _repositoryWrapper.BlockTitlesRepository.GetAllAsync(
            new QueryOptions<BlockTitle>
            {
                OrderByASC = blockTitle => blockTitle.Id,
                Include = query => query
                    .Include(blockTitle => blockTitle.Localizations.OrderBy(localization => localization.LanguageId))
                        .ThenInclude(localization => localization.Language),
                AsNoTracking = true
            });

        return Result.Ok(_mapper.Map<List<BlockTitleDto>>(blockTitles));
    }
}

using AutoMapper;
using FluentResults;
using MediatR;
using Microsoft.EntityFrameworkCore;
using VictoryCenter.BLL.DTOs.Public.BlockTitles;
using VictoryCenter.DAL.Entities;
using VictoryCenter.DAL.Repositories.Interfaces.Base;
using VictoryCenter.DAL.Repositories.Options;

namespace VictoryCenter.BLL.Queries.Public.BlockTitles.GetAll;

public class GetPublicBlockTitlesHandler : IRequestHandler<GetPublicBlockTitlesQuery, Result<List<PublicBlockTitleDto>>>
{
    private readonly IMapper _mapper;
    private readonly IRepositoryWrapper _repositoryWrapper;

    public GetPublicBlockTitlesHandler(IMapper mapper, IRepositoryWrapper repositoryWrapper)
    {
        _mapper = mapper;
        _repositoryWrapper = repositoryWrapper;
    }

    public async Task<Result<List<PublicBlockTitleDto>>> Handle(
        GetPublicBlockTitlesQuery request,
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

        return Result.Ok(_mapper.Map<List<PublicBlockTitleDto>>(blockTitles));
    }
}

using AutoMapper;
using FluentResults;
using MediatR;
using Microsoft.EntityFrameworkCore;
using VictoryCenter.BLL.DTOs.Admin.ScientificPublications;
using VictoryCenter.BLL.Errors;
using VictoryCenter.DAL.Entities;
using VictoryCenter.DAL.Repositories.Interfaces.Base;
using VictoryCenter.DAL.Repositories.Options;

namespace VictoryCenter.BLL.Queries.Admin.ScientificPublications.GetById;

public class GetScientificPublicationByIdHandler
    : IRequestHandler<GetScientificPublicationByIdQuery, Result<ScientificPublicationDto>>
{
    private readonly IMapper _mapper;
    private readonly IRepositoryWrapper _repositoryWrapper;

    public GetScientificPublicationByIdHandler(IMapper mapper, IRepositoryWrapper repositoryWrapper)
    {
        _mapper = mapper;
        _repositoryWrapper = repositoryWrapper;
    }

    public async Task<Result<ScientificPublicationDto>> Handle(
        GetScientificPublicationByIdQuery request,
        CancellationToken cancellationToken)
    {
        var item = await _repositoryWrapper.ScientificPublicationsRepository.GetFirstOrDefaultAsync(
            new QueryOptions<ScientificPublication>
            {
                Filter = entity => entity.Id == request.Id,
                Include = query => query
                    .AsSplitQuery()
                    .Include(entity => entity.Localizations)
                        .ThenInclude(localization => localization.Language),
                AsNoTracking = true
            });

        return item is null
            ? Result.Fail<ScientificPublicationDto>(NotFoundErrors.NotFound(request.Id, typeof(ScientificPublication)))
            : Result.Ok(_mapper.Map<ScientificPublicationDto>(item));
    }
}

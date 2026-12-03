using AutoMapper;
using FluentResults;
using MediatR;
using VictoryCenter.BLL.DTOs.Public.CompanyProfile;
using VictoryCenter.BLL.Helpers;
using VictoryCenter.DAL.Repositories.Interfaces.Base;
using VictoryCenter.DAL.Repositories.Options;

namespace VictoryCenter.BLL.Queries.Public.CompanyProfile.Get;

public class GetPublicCompanyProfileHandler : IRequestHandler<GetPublicCompanyProfileQuery, Result<PublicCompanyProfileDto>>
{
    private readonly IRepositoryWrapper _repositoryWrapper;
    private readonly IMapper _mapper;

    public GetPublicCompanyProfileHandler(IRepositoryWrapper repositoryWrapper, IMapper mapper)
    {
        _repositoryWrapper = repositoryWrapper;
        _mapper = mapper;
    }

    public async Task<Result<PublicCompanyProfileDto>> Handle(GetPublicCompanyProfileQuery request, CancellationToken cancellationToken)
    {
        var entity = await _repositoryWrapper.CompanyProfileRepository.GetFirstOrDefaultAsync(
            new QueryOptions<DAL.Entities.CompanyProfile>
            {
                Include = CompanyProfileHelper.IncludeFullGraph,
                AsNoTracking = true
            });

        if (entity is null)
        {
            return Result.Ok(new PublicCompanyProfileDto
            {
                Contacts = new PublicCompanyProfileContactsDto(),
                Requisites = CompanyProfileHelper.CreateEmptyRequisites(),
                SocialLinks = []
            });
        }

        return Result.Ok(_mapper.Map<PublicCompanyProfileDto>(entity));
    }
}

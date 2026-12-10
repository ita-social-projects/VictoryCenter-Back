using FluentResults;
using MediatR;
using VictoryCenter.BLL.DTOs.Common.SectionVisibility;
using VictoryCenter.DAL.Enums;
using VictoryCenter.DAL.Repositories.Interfaces.Base;
using VictoryCenter.DAL.Repositories.Options;
using SectionVisibilityEntity = VictoryCenter.DAL.Entities.SectionVisibility;

namespace VictoryCenter.BLL.Queries.Public.SectionVisibility.GetAll;

public class GetAllSectionVisibilitiesHandler
    : IRequestHandler<GetAllSectionVisibilitiesQuery, Result<List<SectionVisibilityDto>>>
{
    private readonly IRepositoryWrapper _repositoryWrapper;

    public GetAllSectionVisibilitiesHandler(IRepositoryWrapper repositoryWrapper)
    {
        _repositoryWrapper = repositoryWrapper;
    }

    public async Task<Result<List<SectionVisibilityDto>>> Handle(
        GetAllSectionVisibilitiesQuery request,
        CancellationToken cancellationToken)
    {
        var stored = await _repositoryWrapper.SectionVisibilitiesRepository.GetAllAsync(
            new QueryOptions<SectionVisibilityEntity> { AsNoTracking = true });

        var hiddenBySection = stored.ToDictionary(v => v.Section, v => v.IsHidden);

        var result = Enum.GetValues<PublicSection>()
            .Select(section => new SectionVisibilityDto
            {
                Section = section,
                IsHidden = hiddenBySection.GetValueOrDefault(section),
            })
            .ToList();

        return Result.Ok(result);
    }
}

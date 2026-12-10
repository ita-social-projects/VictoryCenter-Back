using MediatR;
using VictoryCenter.DAL.Repositories.Interfaces.Base;

namespace VictoryCenter.BLL.Queries.Public.SectionVisibility.IsHidden;

public class IsSectionHiddenHandler : IRequestHandler<IsSectionHiddenQuery, bool>
{
    private readonly IRepositoryWrapper _repositoryWrapper;

    public IsSectionHiddenHandler(IRepositoryWrapper repositoryWrapper)
    {
        _repositoryWrapper = repositoryWrapper;
    }

    public Task<bool> Handle(IsSectionHiddenQuery request, CancellationToken cancellationToken)
        => _repositoryWrapper.SectionVisibilitiesRepository.IsHiddenAsync(request.Section, cancellationToken);
}

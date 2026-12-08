using FluentResults;
using MediatR;
using Microsoft.EntityFrameworkCore;
using VictoryCenter.BLL.Constants;
using VictoryCenter.BLL.DTOs.Common.SectionVisibility;
using VictoryCenter.BLL.Errors;
using VictoryCenter.BLL.Helpers;
using VictoryCenter.DAL.Repositories.Interfaces.Base;
using VictoryCenter.DAL.Repositories.Options;
using SectionVisibilityEntity = VictoryCenter.DAL.Entities.SectionVisibility;

namespace VictoryCenter.BLL.Commands.Admin.SectionVisibility.Update;

public class UpdateSectionVisibilityHandler
    : IRequestHandler<UpdateSectionVisibilityCommand, Result<SectionVisibilityDto>>
{
    private readonly IRepositoryWrapper _repositoryWrapper;
    private readonly TimeProvider _timeProvider;

    public UpdateSectionVisibilityHandler(IRepositoryWrapper repositoryWrapper, TimeProvider timeProvider)
    {
        _repositoryWrapper = repositoryWrapper;
        _timeProvider = timeProvider;
    }

    public async Task<Result<SectionVisibilityDto>> Handle(
        UpdateSectionVisibilityCommand request,
        CancellationToken cancellationToken)
    {
        var isHidden = request.Dto.IsHidden!.Value;
        var repository = _repositoryWrapper.SectionVisibilitiesRepository;

        var entity = await repository.GetFirstOrDefaultAsync(new QueryOptions<SectionVisibilityEntity>
        {
            Filter = v => v.Section == request.Section,
            AsNoTracking = false,
        });

        if (entity is null)
        {
            await repository.CreateAsync(new SectionVisibilityEntity
            {
                Section = request.Section,
                IsHidden = isHidden,
                CreatedAt = _timeProvider.GetUtcNow(),
            });
        }
        else
        {
            entity.IsHidden = isHidden;
        }

        try
        {
            await _repositoryWrapper.SaveChangesAsync();
        }
        catch (DbUpdateException exception) when (exception.IsUniqueConstraintException())
        {
            return Result.Fail<SectionVisibilityDto>(
                new ConcurrencyConflictError(ErrorMessagesConstants.ConcurrencyConflict()));
        }

        return Result.Ok(new SectionVisibilityDto { Section = request.Section, IsHidden = isHidden });
    }
}

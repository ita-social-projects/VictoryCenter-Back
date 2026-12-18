using System.Data;
using FluentResults;
using MediatR;
using Microsoft.EntityFrameworkCore;
using VictoryCenter.BLL.Constants;
using VictoryCenter.BLL.Errors;
using VictoryCenter.BLL.Interfaces.ReorderService;
using VictoryCenter.DAL.Entities;
using VictoryCenter.DAL.Repositories.Interfaces.Base;
using VictoryCenter.DAL.Repositories.Options;

namespace VictoryCenter.BLL.Commands.Admin.ScientificPublications.Delete;

public class DeleteScientificPublicationHandler : IRequestHandler<DeleteScientificPublicationCommand, Result<long>>
{
    private readonly IRepositoryWrapper _repositoryWrapper;
    private readonly IReorderService _reorderService;

    public DeleteScientificPublicationHandler(IRepositoryWrapper repositoryWrapper, IReorderService reorderService)
    {
        _repositoryWrapper = repositoryWrapper;
        _reorderService = reorderService;
    }

    public async Task<Result<long>> Handle(DeleteScientificPublicationCommand request, CancellationToken cancellationToken)
    {
        try
        {
            var entity = await _repositoryWrapper.ScientificPublicationsRepository.GetFirstOrDefaultAsync(
                new QueryOptions<ScientificPublication>
                {
                    Filter = item => item.Id == request.Id,
                    AsNoTracking = false
                });

            if (entity is null)
            {
                return Result.Fail<long>(NotFoundErrors.NotFound(request.Id, typeof(ScientificPublication)));
            }

            await using var transaction = await _repositoryWrapper.BeginTransactionAsync(
                IsolationLevel.Serializable, cancellationToken);

            _repositoryWrapper.ScientificPublicationsRepository.Delete(entity);

            if (await _repositoryWrapper.SaveChangesAsync() <= 0)
            {
                return Result.Fail<long>(ErrorMessagesConstants.FailedToDeleteEntity(typeof(ScientificPublication)));
            }

            await _reorderService.RenumberPriorityAsync<ScientificPublication>();
            await transaction.CommitAsync(cancellationToken);

            return Result.Ok(request.Id);
        }
        catch (DbUpdateException)
        {
            return Result.Fail<long>(ErrorMessagesConstants.FailedToDeleteEntity(typeof(ScientificPublication)));
        }
    }
}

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

namespace VictoryCenter.BLL.Commands.Admin.MediaCoverageItems.Delete;

/// <summary>
/// Deletes a media coverage item and its translations. The referenced image record is not deleted here:
/// as with other image-owning entities, the client removes it through the image API once it is unused.
/// </summary>
public class DeleteMediaCoverageItemHandler : IRequestHandler<DeleteMediaCoverageItemCommand, Result<long>>
{
    private readonly IRepositoryWrapper _repositoryWrapper;
    private readonly IReorderService _reorderService;

    public DeleteMediaCoverageItemHandler(IRepositoryWrapper repositoryWrapper, IReorderService reorderService)
    {
        _repositoryWrapper = repositoryWrapper;
        _reorderService = reorderService;
    }

    public async Task<Result<long>> Handle(DeleteMediaCoverageItemCommand request, CancellationToken cancellationToken)
    {
        try
        {
            var entity = await _repositoryWrapper.MediaCoverageItemsRepository.GetFirstOrDefaultAsync(
                new QueryOptions<MediaCoverageItem>
                {
                    Filter = item => item.Id == request.Id,
                    AsNoTracking = false
                });

            if (entity is null)
            {
                return Result.Fail<long>(NotFoundErrors.NotFound(request.Id, typeof(MediaCoverageItem)));
            }

            await using var transaction = await _repositoryWrapper.BeginTransactionAsync(
                IsolationLevel.Serializable, cancellationToken);

            _repositoryWrapper.MediaCoverageItemsRepository.Delete(entity);

            if (await _repositoryWrapper.SaveChangesAsync() <= 0)
            {
                return Result.Fail<long>(ErrorMessagesConstants.FailedToDeleteEntity(typeof(MediaCoverageItem)));
            }

            await _reorderService.RenumberPriorityAsync<MediaCoverageItem>();
            await transaction.CommitAsync(cancellationToken);

            return Result.Ok(request.Id);
        }
        catch (DbUpdateException)
        {
            return Result.Fail<long>(ErrorMessagesConstants.FailedToDeleteEntity(typeof(MediaCoverageItem)));
        }
    }
}

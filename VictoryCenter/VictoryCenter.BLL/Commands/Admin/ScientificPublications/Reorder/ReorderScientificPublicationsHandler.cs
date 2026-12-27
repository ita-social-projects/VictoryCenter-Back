using FluentResults;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using VictoryCenter.BLL.Constants;
using VictoryCenter.BLL.Errors;
using VictoryCenter.BLL.Exceptions.ReorderExceptions;
using VictoryCenter.BLL.Interfaces.ReorderService;
using VictoryCenter.DAL.Entities;

namespace VictoryCenter.BLL.Commands.Admin.ScientificPublications.Reorder;

public class ReorderScientificPublicationsHandler : IRequestHandler<ReorderScientificPublicationsCommand, Result<Unit>>
{
    private readonly IValidator<ReorderScientificPublicationsCommand> _validator;
    private readonly IReorderService _reorderService;

    public ReorderScientificPublicationsHandler(
        IValidator<ReorderScientificPublicationsCommand> validator,
        IReorderService reorderService)
    {
        _validator = validator;
        _reorderService = reorderService;
    }

    public async Task<Result<Unit>> Handle(ReorderScientificPublicationsCommand request, CancellationToken cancellationToken)
    {
        try
        {
            await _validator.ValidateAndThrowAsync(request, cancellationToken);

            await _reorderService.SwapElementsAsync<ScientificPublication>(
                request.ReorderScientificPublicationsDto.OrderedIds,
                item => item.Id);

            return Result.Ok(Unit.Value);
        }
        catch (ValidationException ex)
        {
            return Result.Fail(ex.Errors.Select(e => (IError)new ValidationError(e.PropertyName, e.ErrorMessage)));
        }
        catch (ReorderException ex)
        {
            return Result.Fail(ReorderConstants.ErrorWithReordering(ex.Message));
        }
        catch (DbUpdateException)
        {
            return Result.Fail<Unit>(ErrorMessagesConstants.FailedToUpdateEntityInDatabase(typeof(ScientificPublication)));
        }
    }
}

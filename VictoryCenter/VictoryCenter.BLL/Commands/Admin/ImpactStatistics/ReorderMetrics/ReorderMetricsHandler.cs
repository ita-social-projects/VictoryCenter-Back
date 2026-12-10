using System.Data;
using FluentResults;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using VictoryCenter.BLL.Constants;
using VictoryCenter.BLL.Errors;
using VictoryCenter.BLL.Exceptions.ReorderExceptions;
using VictoryCenter.DAL.Entities;
using VictoryCenter.DAL.Repositories.Interfaces.Base;
using VictoryCenter.DAL.Repositories.Options;

namespace VictoryCenter.BLL.Commands.Admin.ImpactStatistics.ReorderMetrics;

public class ReorderMetricsHandler : IRequestHandler<ReorderMetricsCommand, Result<Unit>>
{
    private readonly IValidator<ReorderMetricsCommand> _validator;
    private readonly IRepositoryWrapper _repositoryWrapper;

    public ReorderMetricsHandler(
        IValidator<ReorderMetricsCommand> validator,
        IRepositoryWrapper repositoryWrapper)
    {
        _validator = validator;
        _repositoryWrapper = repositoryWrapper;
    }

    public async Task<Result<Unit>> Handle(ReorderMetricsCommand request, CancellationToken cancellationToken)
    {
        try
        {
            await _validator.ValidateAndThrowAsync(request, cancellationToken);

            var orderedIds = request.ReorderDto.OrderedIds;
            var statisticId = request.ReorderDto.StatisticId;

            await using var transaction = await _repositoryWrapper.BeginTransactionAsync(
                IsolationLevel.Serializable, cancellationToken);

            var metrics = (await _repositoryWrapper.MetricRepository.GetAllAsync(new QueryOptions<Metric>
            {
                Filter = m => m.StatisticId == statisticId,
                AsNoTracking = false
            }))
            .OrderBy(m => m.Priority)
            .ThenBy(m => m.Id)
            .ToList();

            var metricIds = metrics.Select(m => m.Id).ToHashSet();
            var requestedIds = orderedIds.ToHashSet();

            if (orderedIds.Count != metrics.Count || !requestedIds.SetEquals(metricIds))
            {
                var matchedCount = orderedIds.Count(id => metricIds.Contains(id));
                throw new ReorderException(ReorderConstants.NotAllEntitiesFoundForReorder(
                    foundCount: matchedCount,
                    expectedCount: metrics.Count));
            }

            var metricsById = metrics.ToDictionary(m => m.Id);

            long priority = 0;
            foreach (var metricId in orderedIds)
            {
                var metric = metricsById[metricId];
                if (metric.Priority != priority)
                {
                    metric.Priority = priority;
                    _repositoryWrapper.MetricRepository.Update(metric);
                }

                priority++;
            }

            await _repositoryWrapper.SaveChangesAsync();
            await transaction.CommitAsync(cancellationToken);

            return Result.Ok();
        }
        catch (ValidationException ex)
        {
            return Result.Fail<Unit>(ex.Errors.Select(e => (IError)new ValidationError(e.PropertyName, e.ErrorMessage)));
        }
        catch (ReorderException ex)
        {
            return Result.Fail(ReorderConstants.ErrorWithReordering(ex.Message));
        }
        catch (DbUpdateException)
        {
            return Result.Fail<Unit>(ErrorMessagesConstants.FailedToUpdateEntityInDatabase(typeof(Metric)));
        }
    }
}

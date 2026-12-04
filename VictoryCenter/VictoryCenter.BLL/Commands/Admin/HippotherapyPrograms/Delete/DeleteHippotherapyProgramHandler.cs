using System.Data;
using FluentResults;
using MediatR;
using Microsoft.EntityFrameworkCore;
using VictoryCenter.BLL.Constants;
using VictoryCenter.BLL.Errors;
using VictoryCenter.DAL.Entities;
using VictoryCenter.DAL.Entities.HippotherapyProgramContents;
using VictoryCenter.DAL.Repositories.Interfaces.Base;
using VictoryCenter.DAL.Repositories.Options;

namespace VictoryCenter.BLL.Commands.Admin.HippotherapyPrograms.Delete;

public class DeleteHippotherapyProgramHandler : IRequestHandler<DeleteHippotherapyProgramCommand, Result<long>>
{
    private readonly IRepositoryWrapper _repositoryWrapper;

    public DeleteHippotherapyProgramHandler(IRepositoryWrapper repositoryWrapper)
    {
        _repositoryWrapper = repositoryWrapper;
    }

    public async Task<Result<long>> Handle(DeleteHippotherapyProgramCommand request, CancellationToken cancellationToken)
    {
        var entityToDelete = await _repositoryWrapper.HippotherapyProgramsRepository.GetFirstOrDefaultAsync(new QueryOptions<HippotherapyProgram>
        {
            Filter = program => program.Id == request.Id,
            Include = program => program
                .Include(p => p.Categories)
                .Include(p => p.Sections)
                .ThenInclude(s => s.Contents)
        });

        if (entityToDelete is null)
        {
            return Result.Fail<long>(new NotFoundError(ErrorMessagesConstants
                .NotFound(request.Id, typeof(HippotherapyProgram))));
        }

        var faqQuestionIds = entityToDelete.Sections
            .SelectMany(s => s.Contents)
            .OfType<FaqQuestionProgramContent>()
            .Select(c => c.FaqQuestionId)
            .Distinct()
            .ToList();

        await using var transaction = await _repositoryWrapper.BeginTransactionAsync(
            IsolationLevel.Serializable, cancellationToken);

        entityToDelete.Categories.Clear();
        _repositoryWrapper.HippotherapyProgramsRepository.Delete(entityToDelete);

        if (await _repositoryWrapper.SaveChangesAsync() <= 0)
        {
            return Result.Fail(ErrorMessagesConstants.FailedToDeleteEntity(typeof(HippotherapyProgram)));
        }

        if (faqQuestionIds.Count > 0)
        {
            var orphanedFaqQuestions = await _repositoryWrapper.FaqQuestionsRepository.GetAllAsync(
                new QueryOptions<FaqQuestion>
                {
                    Filter = q => faqQuestionIds.Contains(q.Id)
                });

            _repositoryWrapper.FaqQuestionsRepository.DeleteRange(orphanedFaqQuestions);
            await _repositoryWrapper.SaveChangesAsync();
        }

        await transaction.CommitAsync(cancellationToken);

        return Result.Ok(entityToDelete.Id);
    }
}

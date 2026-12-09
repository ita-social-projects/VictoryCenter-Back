using FluentResults;
using VictoryCenter.BLL.Errors;
using VictoryCenter.DAL.Entities;
using VictoryCenter.DAL.Entities.HippotherapyProgramContents;
using VictoryCenter.DAL.Enums;
using VictoryCenter.DAL.Repositories.Interfaces.Base;
using VictoryCenter.DAL.Repositories.Options;

namespace VictoryCenter.BLL.Helpers;

public static class FaqQuestionHelper
{
    public static async Task<Result> AssignSectionContentFaqQuestionsAsync(
        IRepositoryWrapper repositoryWrapper,
        IEnumerable<HippotherapyProgramSection> sections,
        bool onlyPublished = false)
    {
        var faqQuestionIds = (sections ?? [])
            .SelectMany(s => s.Contents ?? [])
            .OfType<FaqQuestionProgramContent>()
            .Select(c => c.FaqQuestionId)
            .Distinct()
            .ToList();

        if (faqQuestionIds.Count == 0)
        {
            return Result.Ok();
        }

        var faqQuestions = await repositoryWrapper.FaqQuestionsRepository.GetAllAsync(
            new QueryOptions<FaqQuestion>
            {
                Filter = q => faqQuestionIds.Contains(q.Id),
                AsNoTracking = false
            });

        var faqQuestionsById = faqQuestions.ToDictionary(q => q.Id);

        var missingIds = faqQuestionIds.Where(id => !faqQuestionsById.ContainsKey(id)).ToList();

        if (missingIds.Count > 0)
        {
            return Result.Fail(NotFoundErrors.NotFound(missingIds, typeof(FaqQuestion)));
        }

        foreach (var contents in (sections ?? []).Select(s => s.Contents ?? []))
        {
            foreach (var content in contents.OfType<FaqQuestionProgramContent>().ToList())
            {
                var faqQuestion = faqQuestionsById[content.FaqQuestionId];

                if (onlyPublished && faqQuestion.Status != Status.Published)
                {
                    contents.Remove(content);
                    continue;
                }

                content.FaqQuestion = faqQuestion;
            }
        }

        return Result.Ok();
    }
}

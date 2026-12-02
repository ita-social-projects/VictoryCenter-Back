using FluentResults;
using MediatR;
using VictoryCenter.BLL.DTOs.Admin.Localization.FaqQuestions;

namespace VictoryCenter.BLL.Queries.Admin.Localization.FaqQuestions.GetByFaqQuestionId;

public record GetByFaqQuestionIdQuery(long Id, LocalizationReadScope Scope = LocalizationReadScope.All)
    : IRequest<Result<IEnumerable<FaqQuestionLocalizationDto>>>;

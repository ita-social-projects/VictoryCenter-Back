using FluentResults;
using MediatR;
using VictoryCenter.BLL.DTOs.Admin.Localization.HippotherapyProgram;

namespace VictoryCenter.BLL.Queries.Admin.Localization.HippotherapyPrograms.GetByEntityId;

public record GetHippotherapyProgramLocalizationByEntityIdQuery(long Id, LocalizationReadScope Scope = LocalizationReadScope.All)
    : IRequest<Result<IEnumerable<HippotherapyProgramLocalizationDto>>>;

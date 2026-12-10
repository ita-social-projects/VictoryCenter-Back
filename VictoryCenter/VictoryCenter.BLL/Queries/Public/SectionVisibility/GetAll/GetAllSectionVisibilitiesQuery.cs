using FluentResults;
using MediatR;
using VictoryCenter.BLL.DTOs.Common.SectionVisibility;

namespace VictoryCenter.BLL.Queries.Public.SectionVisibility.GetAll;

public record GetAllSectionVisibilitiesQuery : IRequest<Result<List<SectionVisibilityDto>>>;

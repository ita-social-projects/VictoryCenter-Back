using FluentResults;
using MediatR;
using VictoryCenter.BLL.Behaviors.Abstractions;
using VictoryCenter.BLL.DTOs.Common.SectionVisibility;
using VictoryCenter.DAL.Enums;

namespace VictoryCenter.BLL.Commands.Admin.SectionVisibility.Update;

public record UpdateSectionVisibilityCommand(PublicSection Section, UpdateSectionVisibilityDto Dto)
    : IRequest<Result<SectionVisibilityDto>>, IBaseValidatableRequest;

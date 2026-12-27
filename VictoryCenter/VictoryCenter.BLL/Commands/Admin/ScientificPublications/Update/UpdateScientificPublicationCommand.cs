using FluentResults;
using MediatR;
using VictoryCenter.BLL.DTOs.Admin.ScientificPublications;

namespace VictoryCenter.BLL.Commands.Admin.ScientificPublications.Update;

public record UpdateScientificPublicationCommand(UpdateScientificPublicationDto UpdateScientificPublicationDto, long Id)
    : IRequest<Result<ScientificPublicationDto>>;

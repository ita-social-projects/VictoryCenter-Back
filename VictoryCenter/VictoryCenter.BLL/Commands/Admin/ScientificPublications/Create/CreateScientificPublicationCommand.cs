using FluentResults;
using MediatR;
using VictoryCenter.BLL.DTOs.Admin.ScientificPublications;

namespace VictoryCenter.BLL.Commands.Admin.ScientificPublications.Create;

public record CreateScientificPublicationCommand(CreateScientificPublicationDto CreateScientificPublicationDto)
    : IRequest<Result<ScientificPublicationDto>>;

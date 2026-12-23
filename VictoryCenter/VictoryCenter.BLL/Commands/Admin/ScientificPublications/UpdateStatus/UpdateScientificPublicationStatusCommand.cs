using FluentResults;
using MediatR;
using VictoryCenter.BLL.DTOs.Admin.ScientificPublications;

namespace VictoryCenter.BLL.Commands.Admin.ScientificPublications.UpdateStatus;

public record UpdateScientificPublicationStatusCommand(long Id, UpdateScientificPublicationStatusDto Status)
    : IRequest<Result<ScientificPublicationDto>>;

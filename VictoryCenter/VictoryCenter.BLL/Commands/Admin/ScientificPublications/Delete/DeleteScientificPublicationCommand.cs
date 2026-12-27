using FluentResults;
using MediatR;

namespace VictoryCenter.BLL.Commands.Admin.ScientificPublications.Delete;

public record DeleteScientificPublicationCommand(long Id)
    : IRequest<Result<long>>;

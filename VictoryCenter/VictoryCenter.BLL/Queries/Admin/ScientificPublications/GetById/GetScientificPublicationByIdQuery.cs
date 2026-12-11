using FluentResults;
using MediatR;
using VictoryCenter.BLL.DTOs.Admin.ScientificPublications;

namespace VictoryCenter.BLL.Queries.Admin.ScientificPublications.GetById;

public record GetScientificPublicationByIdQuery(long Id) : IRequest<Result<ScientificPublicationDto>>;

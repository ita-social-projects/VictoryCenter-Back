using FluentResults;
using MediatR;
using VictoryCenter.BLL.DTOs.Admin.ScientificPublications;

namespace VictoryCenter.BLL.Queries.Admin.ScientificPublications.GetFile;

public record GetScientificPublicationFileQuery(long Id, bool PublishedOnly = false)
    : IRequest<Result<ScientificPublicationFileDto>>;

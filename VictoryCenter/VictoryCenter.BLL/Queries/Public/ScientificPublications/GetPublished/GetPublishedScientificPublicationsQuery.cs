using FluentResults;
using MediatR;
using VictoryCenter.BLL.DTOs.Public.ScientificPublications;

namespace VictoryCenter.BLL.Queries.Public.ScientificPublications.GetPublished;

public record GetPublishedScientificPublicationsQuery(long? LanguageId = null)
    : IRequest<Result<List<PublishedScientificPublicationDto>>>;

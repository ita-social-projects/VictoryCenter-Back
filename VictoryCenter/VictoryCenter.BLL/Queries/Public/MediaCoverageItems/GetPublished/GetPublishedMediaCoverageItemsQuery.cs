using FluentResults;
using MediatR;
using VictoryCenter.BLL.DTOs.Public.MediaCoverageItems;

namespace VictoryCenter.BLL.Queries.Public.MediaCoverageItems.GetPublished;

public record GetPublishedMediaCoverageItemsQuery : IRequest<Result<List<PublishedMediaCoverageItemDto>>>;

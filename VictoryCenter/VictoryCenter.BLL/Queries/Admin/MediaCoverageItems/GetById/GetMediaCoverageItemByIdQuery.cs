using FluentResults;
using MediatR;
using VictoryCenter.BLL.DTOs.Admin.MediaCoverageItems;

namespace VictoryCenter.BLL.Queries.Admin.MediaCoverageItems.GetById;

public record GetMediaCoverageItemByIdQuery(long Id) : IRequest<Result<MediaCoverageItemDto>>;

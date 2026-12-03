using FluentResults;
using MediatR;
using VictoryCenter.BLL.DTOs.Admin.Localization.MediaCoverageItems;

namespace VictoryCenter.BLL.Queries.Admin.Localization.MediaCoverageItems.GetByEntityId;

public record GetMediaCoverageItemLocalizationsByEntityIdQuery(long EntityId)
    : IRequest<Result<List<MediaCoverageItemLocalizationDto>>>;

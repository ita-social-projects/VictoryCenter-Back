using FluentResults;
using MediatR;
using VictoryCenter.BLL.DTOs.Admin.MediaCoverageItems;
using VictoryCenter.BLL.Enums;

namespace VictoryCenter.BLL.Queries.Admin.MediaCoverageItems.GetAll;

public record GetAllMediaCoverageItemsQuery(TranslationStatusFilter? TranslationStatusFilter = null)
    : IRequest<Result<IEnumerable<MediaCoverageItemDto>>>;

using FluentResults;
using MediatR;
using VictoryCenter.BLL.DTOs.Admin.MediaCoverageItems;

namespace VictoryCenter.BLL.Commands.Admin.MediaCoverageItems.Reorder;

public record ReorderMediaCoverageItemsCommand(ReorderMediaCoverageItemsDto ReorderMediaCoverageItemsDto)
    : IRequest<Result<Unit>>;

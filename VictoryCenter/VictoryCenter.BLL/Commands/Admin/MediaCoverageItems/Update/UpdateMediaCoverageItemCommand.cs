using FluentResults;
using MediatR;
using VictoryCenter.BLL.DTOs.Admin.MediaCoverageItems;

namespace VictoryCenter.BLL.Commands.Admin.MediaCoverageItems.Update;

public record UpdateMediaCoverageItemCommand(UpdateMediaCoverageItemDto UpdateMediaCoverageItemDto, long Id)
    : IRequest<Result<MediaCoverageItemDto>>;

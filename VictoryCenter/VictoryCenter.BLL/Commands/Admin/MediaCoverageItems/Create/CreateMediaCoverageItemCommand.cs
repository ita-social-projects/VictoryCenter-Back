using FluentResults;
using MediatR;
using VictoryCenter.BLL.DTOs.Admin.MediaCoverageItems;

namespace VictoryCenter.BLL.Commands.Admin.MediaCoverageItems.Create;

public record CreateMediaCoverageItemCommand(CreateMediaCoverageItemDto CreateMediaCoverageItemDto)
    : IRequest<Result<MediaCoverageItemDto>>;

using FluentResults;
using MediatR;

namespace VictoryCenter.BLL.Commands.Admin.MediaCoverageItems.Delete;

public record DeleteMediaCoverageItemCommand(long Id)
    : IRequest<Result<long>>;

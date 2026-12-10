using FluentResults;
using VictoryCenter.BLL.Behaviors.Abstractions;
using VictoryCenter.BLL.DTOs.Admin.BlockTitles;

namespace VictoryCenter.BLL.Commands.Admin.BlockTitles.Update;

public record UpdateBlockTitleCommand(string Key, UpdateBlockTitleDto BlockTitle)
    : IValidatableRequest<Result<BlockTitleDto>>;

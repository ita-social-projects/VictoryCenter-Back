using FluentResults;
using MediatR;
using VictoryCenter.BLL.DTOs.Admin.BlockTitles;

namespace VictoryCenter.BLL.Queries.Admin.BlockTitles.GetAll;

public record GetAllBlockTitlesQuery : IRequest<Result<List<BlockTitleDto>>>;

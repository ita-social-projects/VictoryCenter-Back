using FluentResults;
using MediatR;
using VictoryCenter.BLL.DTOs.Public.BlockTitles;

namespace VictoryCenter.BLL.Queries.Public.BlockTitles.GetAll;

public record GetPublicBlockTitlesQuery : IRequest<Result<List<PublicBlockTitleDto>>>;

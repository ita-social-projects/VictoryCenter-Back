using FluentResults;
using MediatR;
using VictoryCenter.BLL.DTOs.Admin.ScientificPublications;

namespace VictoryCenter.BLL.Commands.Admin.ScientificPublications.Reorder;

public record ReorderScientificPublicationsCommand(ReorderScientificPublicationsDto ReorderScientificPublicationsDto)
    : IRequest<Result<Unit>>;

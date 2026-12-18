using FluentResults;
using MediatR;
using VictoryCenter.BLL.DTOs.Admin.ScientificPublications;
using VictoryCenter.BLL.Enums;

namespace VictoryCenter.BLL.Queries.Admin.ScientificPublications.GetAll;

public record GetAllScientificPublicationsQuery(TranslationStatusFilter? TranslationStatusFilter = null)
    : IRequest<Result<IEnumerable<ScientificPublicationDto>>>;

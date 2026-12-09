using FluentResults;
using MediatR;
using VictoryCenter.BLL.DTOs.Admin.Localization.ScientificPublications;

namespace VictoryCenter.BLL.Queries.Admin.Localization.ScientificPublications.GetByEntityId;

public record GetScientificPublicationLocalizationsByEntityIdQuery(
    long EntityId,
    LocalizationReadScope Scope = LocalizationReadScope.All)
    : IRequest<Result<List<ScientificPublicationLocalizationDto>>>;

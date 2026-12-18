using FluentResults;
using MediatR;
using VictoryCenter.BLL.DTOs.Admin.Localization.ScientificPublications;

namespace VictoryCenter.BLL.Queries.Admin.Localization.ScientificPublications.GetByLanguageId;

public record GetScientificPublicationLocalizationsByLanguageIdQuery(
    long LanguageId,
    LocalizationReadScope Scope = LocalizationReadScope.All)
    : IRequest<Result<List<ScientificPublicationLocalizationDto>>>;

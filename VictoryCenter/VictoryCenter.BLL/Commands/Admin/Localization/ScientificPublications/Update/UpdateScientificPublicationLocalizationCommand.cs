using FluentResults;
using VictoryCenter.BLL.Behaviors.Abstractions;
using VictoryCenter.BLL.DTOs.Admin.Localization.ScientificPublications;

namespace VictoryCenter.BLL.Commands.Admin.Localization.ScientificPublications.Update;

public record UpdateScientificPublicationLocalizationCommand(
    long EntityId,
    long LanguageId,
    UpdateScientificPublicationLocalizationDto Localization)
    : IValidatableRequest<Result<ScientificPublicationLocalizationDto>>;

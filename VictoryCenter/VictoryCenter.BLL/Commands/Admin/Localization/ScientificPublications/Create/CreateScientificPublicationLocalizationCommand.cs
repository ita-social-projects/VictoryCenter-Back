using FluentResults;
using VictoryCenter.BLL.Behaviors.Abstractions;
using VictoryCenter.BLL.DTOs.Admin.Localization.ScientificPublications;

namespace VictoryCenter.BLL.Commands.Admin.Localization.ScientificPublications.Create;

public record CreateScientificPublicationLocalizationCommand(CreateScientificPublicationLocalizationDto Localization)
    : IValidatableRequest<Result<ScientificPublicationLocalizationDto>>;

using FluentResults;
using VictoryCenter.BLL.Behaviors.Abstractions;
using VictoryCenter.BLL.DTOs.Admin.Localization.MediaCoverageItems;

namespace VictoryCenter.BLL.Commands.Admin.Localization.MediaCoverageItems.Create;

public record CreateMediaCoverageItemLocalizationCommand(CreateMediaCoverageItemLocalizationDto Localization)
    : IValidatableRequest<Result<MediaCoverageItemLocalizationDto>>;

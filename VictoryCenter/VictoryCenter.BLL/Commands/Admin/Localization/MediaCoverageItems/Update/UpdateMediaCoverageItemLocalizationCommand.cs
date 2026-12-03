using FluentResults;
using VictoryCenter.BLL.Behaviors.Abstractions;
using VictoryCenter.BLL.DTOs.Admin.Localization.MediaCoverageItems;

namespace VictoryCenter.BLL.Commands.Admin.Localization.MediaCoverageItems.Update;

public record UpdateMediaCoverageItemLocalizationCommand(
    long EntityId,
    long LanguageId,
    UpdateMediaCoverageItemLocalizationDto Localization)
    : IValidatableRequest<Result<MediaCoverageItemLocalizationDto>>;

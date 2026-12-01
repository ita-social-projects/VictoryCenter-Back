using FluentValidation;
using VictoryCenter.BLL.Commands.Admin.Localization.MediaCoverageItems.Update;
using VictoryCenter.BLL.DTOs.Admin.Localization.MediaCoverageItems;
using VictoryCenter.BLL.Validators.MediaCoverageItems;

namespace VictoryCenter.BLL.Validators.Localization.MediaCoverageItems;

public class UpdateMediaCoverageItemLocalizationValidator
    : AbstractValidator<UpdateMediaCoverageItemLocalizationCommand>
{
    public UpdateMediaCoverageItemLocalizationValidator()
    {
        RuleFor(command => command.EntityId).GreaterThan(0);
        RuleFor(command => command.LanguageId).GreaterThan(0);

        RuleFor(command => command.Localization.AltText)
            .MediaCoverageAltText(nameof(UpdateMediaCoverageItemLocalizationDto.AltText));
    }
}

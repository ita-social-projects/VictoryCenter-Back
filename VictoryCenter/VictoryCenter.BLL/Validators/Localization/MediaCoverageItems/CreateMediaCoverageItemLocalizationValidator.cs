using FluentValidation;
using VictoryCenter.BLL.Commands.Admin.Localization.MediaCoverageItems.Create;
using VictoryCenter.BLL.Constants;
using VictoryCenter.BLL.Constants.Localization;
using VictoryCenter.BLL.DTOs.Admin.Localization.MediaCoverageItems;
using VictoryCenter.BLL.Validators.MediaCoverageItems;

namespace VictoryCenter.BLL.Validators.Localization.MediaCoverageItems;

public class CreateMediaCoverageItemLocalizationValidator
    : AbstractValidator<CreateMediaCoverageItemLocalizationCommand>
{
    public CreateMediaCoverageItemLocalizationValidator()
    {
        RuleFor(command => command.Localization.EntityId).GreaterThan(0);
        RuleFor(command => command.Localization.LanguageId)
            .GreaterThan(0)
            .NotEqual(LocalizationLanguageConstants.PrimaryLanguageId)
            .WithMessage(MediaCoverageItemConstants.LocalizationForPrimaryLanguageNotAllowed);

        RuleFor(command => command.Localization.AltText)
            .MediaCoverageAltText(nameof(CreateMediaCoverageItemLocalizationDto.AltText));
    }
}

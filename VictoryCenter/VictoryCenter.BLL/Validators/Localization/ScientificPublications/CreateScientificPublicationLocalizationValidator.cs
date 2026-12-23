using FluentValidation;
using VictoryCenter.BLL.Commands.Admin.Localization.ScientificPublications.Create;
using VictoryCenter.BLL.Constants;
using VictoryCenter.BLL.Constants.Localization;
using VictoryCenter.BLL.DTOs.Admin.Localization.ScientificPublications;
using VictoryCenter.BLL.Validators.ScientificPublications;

namespace VictoryCenter.BLL.Validators.Localization.ScientificPublications;

public class CreateScientificPublicationLocalizationValidator
    : AbstractValidator<CreateScientificPublicationLocalizationCommand>
{
    public CreateScientificPublicationLocalizationValidator()
    {
        RuleFor(command => command.Localization.EntityId).GreaterThan(0);
        RuleFor(command => command.Localization.LanguageId)
            .GreaterThan(0)
            .NotEqual(LocalizationLanguageConstants.PrimaryLanguageId)
            .WithMessage(ScientificPublicationConstants.LocalizationForPrimaryLanguageNotAllowed);

        RuleFor(command => command.Localization.Title)
            .ScientificPublicationTitle(nameof(CreateScientificPublicationLocalizationDto.Title));
        RuleFor(command => command.Localization.Description)
            .ScientificPublicationDescription(nameof(CreateScientificPublicationLocalizationDto.Description));
    }
}

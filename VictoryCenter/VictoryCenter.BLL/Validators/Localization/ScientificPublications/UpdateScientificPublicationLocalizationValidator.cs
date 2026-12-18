using FluentValidation;
using VictoryCenter.BLL.Commands.Admin.Localization.ScientificPublications.Update;
using VictoryCenter.BLL.DTOs.Admin.Localization.ScientificPublications;
using VictoryCenter.BLL.Validators.ScientificPublications;

namespace VictoryCenter.BLL.Validators.Localization.ScientificPublications;

public class UpdateScientificPublicationLocalizationValidator
    : AbstractValidator<UpdateScientificPublicationLocalizationCommand>
{
    public UpdateScientificPublicationLocalizationValidator()
    {
        RuleFor(command => command.EntityId).GreaterThan(0);
        RuleFor(command => command.LanguageId).GreaterThan(0);

        RuleFor(command => command.Localization.Title)
            .ScientificPublicationTitle(nameof(UpdateScientificPublicationLocalizationDto.Title));
        RuleFor(command => command.Localization.Description)
            .ScientificPublicationDescription(nameof(UpdateScientificPublicationLocalizationDto.Description));
    }
}

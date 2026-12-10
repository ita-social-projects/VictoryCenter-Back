using FluentValidation;
using VictoryCenter.BLL.Commands.Admin.BlockTitles.Update;
using VictoryCenter.BLL.Constants;
using VictoryCenter.BLL.DTOs.Admin.BlockTitles;

namespace VictoryCenter.BLL.Validators.BlockTitles;

public class UpdateBlockTitleValidator : AbstractValidator<UpdateBlockTitleCommand>
{
    public UpdateBlockTitleValidator(UpdateBlockTitleLocalizationValidator localizationValidator)
    {
        RuleFor(command => command.BlockTitle.Title)
            .BlockTitleText(nameof(UpdateBlockTitleDto.Title));

        RuleFor(command => command.BlockTitle.Localizations)
            .Cascade(CascadeMode.Stop)
            .NotNull()
            .WithMessage(ErrorMessagesConstants.PropertyIsRequired(nameof(UpdateBlockTitleDto.Localizations)))
            .Must(localizations => localizations.TrueForAll(localization => localization is not null))
            .WithMessage(ErrorMessagesConstants.CollectionCannotContainNullElements(
                nameof(UpdateBlockTitleDto.Localizations)))
            .Must(localizations =>
                localizations.DistinctBy(localization => localization.LanguageId).Count() == localizations.Count)
            .WithMessage(ErrorMessagesConstants.CollectionMustContainUniqueValues(
                nameof(UpdateBlockTitleDto.Localizations)));

        RuleForEach(command => command.BlockTitle.Localizations)
            .SetValidator(localizationValidator);
    }
}

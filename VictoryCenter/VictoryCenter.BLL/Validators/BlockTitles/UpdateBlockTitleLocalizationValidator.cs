using FluentValidation;
using VictoryCenter.BLL.Constants;
using VictoryCenter.BLL.Constants.Localization;
using VictoryCenter.BLL.DTOs.Admin.BlockTitles;

namespace VictoryCenter.BLL.Validators.BlockTitles;

public class UpdateBlockTitleLocalizationValidator : AbstractValidator<UpdateBlockTitleLocalizationDto>
{
    public UpdateBlockTitleLocalizationValidator()
    {
        RuleFor(localization => localization.LanguageId)
            .GreaterThan(0)
            .WithMessage(ErrorMessagesConstants.PropertyMustBePositive(
                nameof(UpdateBlockTitleLocalizationDto.LanguageId)))
            .NotEqual(LocalizationLanguageConstants.PrimaryLanguageId)
            .WithMessage(BlockTitleConstants.LocalizationForPrimaryLanguageNotAllowed);

        RuleFor(localization => localization.Title)
            .BlockTitleText(nameof(UpdateBlockTitleLocalizationDto.Title));
    }
}

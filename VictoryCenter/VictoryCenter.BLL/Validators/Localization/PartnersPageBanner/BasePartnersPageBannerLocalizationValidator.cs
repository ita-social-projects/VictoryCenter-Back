using FluentValidation;
using VictoryCenter.BLL.Constants;
using VictoryCenter.BLL.DTOs.Admin.Localization.PartnersPageBanner;
using VictoryCenter.BLL.Helpers;

namespace VictoryCenter.BLL.Validators.Localization.PartnersPageBanner;

public class BasePartnersPageBannerLocalizationValidator : AbstractValidator<UpdatePartnersPageBannerLocalizationDto>
{
    public BasePartnersPageBannerLocalizationValidator()
    {
        RuleFor(x => x.Title)
    .Cascade(CascadeMode.Stop)
    .NotEmpty()
    .WithMessage(ErrorMessagesConstants.PropertyIsRequired(
        nameof(UpdatePartnersPageBannerLocalizationDto.Title)))
    .MaximumLength(PartnerConstants.PartnersPageBannerTitleMaxRawHtmlLength)
    .WithMessage(ErrorMessagesConstants.PropertyMustHaveAMaximumLengthOfNCharacters(
        nameof(UpdatePartnersPageBannerLocalizationDto.Title),
        PartnerConstants.PartnersPageBannerTitleMaxRawHtmlLength))
    .Must(title => HtmlContentHelper.GetVisibleText(title).Length >= PartnerConstants.PartnersPageBannerTitleMinLength)
    .WithMessage(ErrorMessagesConstants.PropertyMustHaveAMinimumVisibleLengthOfNCharacters(
        nameof(UpdatePartnersPageBannerLocalizationDto.Title),
        PartnerConstants.PartnersPageBannerTitleMinLength))
    .Must(title => HtmlContentHelper.GetVisibleText(title).Length <= PartnerConstants.PartnersPageBannerTitleMaxLength)
    .WithMessage(ErrorMessagesConstants.PropertyMustHaveAMaximumVisibleLengthOfNCharacters(
        nameof(UpdatePartnersPageBannerLocalizationDto.Title),
        PartnerConstants.PartnersPageBannerTitleMaxLength));

        RuleFor(x => x.Description)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage(ErrorMessagesConstants.PropertyIsRequired(nameof(UpdatePartnersPageBannerLocalizationDto.Description)))
            .MinimumLength(PartnerConstants.PartnersPageBannerDescriptionMinLength)
            .WithMessage(ErrorMessagesConstants.PropertyMustHaveAMinimumLengthOfNCharacters(nameof(UpdatePartnersPageBannerLocalizationDto.Description), PartnerConstants.PartnersPageBannerDescriptionMinLength))
            .MaximumLength(PartnerConstants.PartnersPageBannerDescriptionMaxLength)
            .WithMessage(ErrorMessagesConstants.PropertyMustHaveAMaximumLengthOfNCharacters(nameof(UpdatePartnersPageBannerLocalizationDto.Description), PartnerConstants.PartnersPageBannerDescriptionMaxLength));
    }
}

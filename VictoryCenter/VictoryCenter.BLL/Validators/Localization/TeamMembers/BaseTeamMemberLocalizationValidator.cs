using FluentValidation;
using VictoryCenter.BLL.Constants;
using VictoryCenter.BLL.Constants.Localization;
using VictoryCenter.BLL.DTOs.Admin.Localization.TeamMembers;
using VictoryCenter.BLL.Helpers;

namespace VictoryCenter.BLL.Validators.Localization.TeamMembers;

public class BaseTeamMemberLocalizationValidator : AbstractValidator<UpdateTeamMemberLocalizationDto>
{
    public BaseTeamMemberLocalizationValidator()
    {
        RuleFor(x => x.FullName)
            .NotEmpty().WithMessage(ErrorMessagesConstants.PropertyIsRequired(nameof(UpdateTeamMemberLocalizationDto.FullName)))
            .MinimumLength(TeamMemberLocalizationConstants.FullNameMinLength).WithMessage(ErrorMessagesConstants.PropertyMustHaveAMinimumLengthOfNCharacters(nameof(UpdateTeamMemberLocalizationDto.FullName), TeamMemberLocalizationConstants.FullNameMinLength))
            .MaximumLength(TeamMemberLocalizationConstants.FullNameMaxLength).WithMessage(ErrorMessagesConstants.PropertyMustHaveAMaximumLengthOfNCharacters(nameof(UpdateTeamMemberLocalizationDto.FullName), TeamMemberLocalizationConstants.FullNameMaxLength));
        RuleFor(x => x.Description)
            .Cascade(CascadeMode.Stop)
            .MaximumLength(TeamMemberLocalizationConstants.DescriptionMaxRawHtmlLength)
            .WithMessage(ErrorMessagesConstants.PropertyMustHaveAMaximumLengthOfNCharacters(
                nameof(UpdateTeamMemberLocalizationDto.Description),
                TeamMemberLocalizationConstants.DescriptionMaxRawHtmlLength))
            .Must(d => HtmlContentHelper.GetVisibleText(d).Length >= TeamMemberLocalizationConstants.DescriptionNameMinLength)
            .WithMessage(ErrorMessagesConstants.PropertyMustHaveAMinimumVisibleLengthOfNCharacters(
                nameof(UpdateTeamMemberLocalizationDto.Description),
                TeamMemberLocalizationConstants.DescriptionNameMinLength))
            .Must(d => HtmlContentHelper.GetVisibleText(d).Length <= TeamMemberLocalizationConstants.DescriptionNameMaxLength)
            .WithMessage(ErrorMessagesConstants.PropertyMustHaveAMaximumVisibleLengthOfNCharacters(
                nameof(UpdateTeamMemberLocalizationDto.Description),
                TeamMemberLocalizationConstants.DescriptionNameMaxLength));
    }
}

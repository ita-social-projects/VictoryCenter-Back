using FluentValidation;
using VictoryCenter.BLL.Constants;

namespace VictoryCenter.BLL.Validators.MediaCoverageItems;

public static class MediaCoverageAltTextValidator
{
    public static IRuleBuilderOptions<T, string> MediaCoverageAltText<T>(
        this IRuleBuilder<T, string> ruleBuilder,
        string propertyName)
    {
        return ruleBuilder
            .Must(text => !string.IsNullOrWhiteSpace(text))
            .WithMessage(ErrorMessagesConstants.PropertyIsRequired(propertyName))
            .Must(text => string.IsNullOrWhiteSpace(text)
                || text.Trim().Length >= MediaCoverageItemConstants.AltTextMinLength)
            .WithMessage(ErrorMessagesConstants.PropertyMustHaveAMinimumLengthOfNCharacters(
                propertyName,
                MediaCoverageItemConstants.AltTextMinLength))
            .Must(text => string.IsNullOrWhiteSpace(text)
                || text.Trim().Length <= MediaCoverageItemConstants.AltTextMaxLength)
            .WithMessage(ErrorMessagesConstants.PropertyMustHaveAMaximumLengthOfNCharacters(
                propertyName,
                MediaCoverageItemConstants.AltTextMaxLength));
    }
}

using FluentValidation;
using VictoryCenter.BLL.Constants;

namespace VictoryCenter.BLL.Validators.ScientificPublications;

public static class ScientificPublicationTextValidator
{
    public static IRuleBuilderOptions<T, string> ScientificPublicationTitle<T>(
        this IRuleBuilder<T, string> ruleBuilder,
        string propertyName)
    {
        return ruleBuilder.TrimmedText(
            propertyName,
            ScientificPublicationConstants.TitleMinLength,
            ScientificPublicationConstants.TitleMaxLength);
    }

    public static IRuleBuilderOptions<T, string> ScientificPublicationDescription<T>(
        this IRuleBuilder<T, string> ruleBuilder,
        string propertyName)
    {
        return ruleBuilder.TrimmedText(
            propertyName,
            ScientificPublicationConstants.DescriptionMinLength,
            ScientificPublicationConstants.DescriptionMaxLength);
    }

    private static IRuleBuilderOptions<T, string> TrimmedText<T>(
        this IRuleBuilder<T, string> ruleBuilder,
        string propertyName,
        int minLength,
        int maxLength)
    {
        return ruleBuilder
            .Must(text => !string.IsNullOrWhiteSpace(text))
            .WithMessage(ErrorMessagesConstants.PropertyIsRequired(propertyName))
            .Must(text => string.IsNullOrWhiteSpace(text) || text.Trim().Length >= minLength)
            .WithMessage(ErrorMessagesConstants.PropertyMustHaveAMinimumLengthOfNCharacters(propertyName, minLength))
            .Must(text => string.IsNullOrWhiteSpace(text) || text.Trim().Length <= maxLength)
            .WithMessage(ErrorMessagesConstants.PropertyMustHaveAMaximumLengthOfNCharacters(propertyName, maxLength));
    }
}

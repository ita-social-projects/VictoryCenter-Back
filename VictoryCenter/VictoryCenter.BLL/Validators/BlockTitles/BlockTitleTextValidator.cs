using System.Globalization;
using FluentValidation;
using VictoryCenter.BLL.Constants;

namespace VictoryCenter.BLL.Validators.BlockTitles;

public static class BlockTitleTextValidator
{
    public static IRuleBuilderOptions<T, string> BlockTitleText<T>(
        this IRuleBuilder<T, string> ruleBuilder,
        string propertyName)
    {
        return ruleBuilder
            .Must(title => !string.IsNullOrWhiteSpace(title))
            .WithMessage(ErrorMessagesConstants.PropertyIsRequired(propertyName))
            .Must(title => string.IsNullOrWhiteSpace(title)
                || title.Trim().Length <= BlockTitleConstants.TitleMaxLength)
            .WithMessage(ErrorMessagesConstants.PropertyMustHaveAMaximumLengthOfNCharacters(
                propertyName,
                BlockTitleConstants.TitleMaxLength))
            .Must(title => string.IsNullOrWhiteSpace(title) || !title.Trim().Any(IsLineBreakOrControl))
            .WithMessage(BlockTitleConstants.TitleMustBeSingleLine);
    }

    private static bool IsLineBreakOrControl(char character) =>
        char.GetUnicodeCategory(character) is UnicodeCategory.Control
            or UnicodeCategory.LineSeparator
            or UnicodeCategory.ParagraphSeparator;
}

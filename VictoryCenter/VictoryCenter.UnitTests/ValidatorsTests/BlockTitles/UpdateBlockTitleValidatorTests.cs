using FluentValidation.TestHelper;
using VictoryCenter.BLL.Commands.Admin.BlockTitles.Update;
using VictoryCenter.BLL.Constants;
using VictoryCenter.BLL.Constants.Localization;
using VictoryCenter.BLL.DTOs.Admin.BlockTitles;
using VictoryCenter.BLL.Validators.BlockTitles;

namespace VictoryCenter.UnitTests.ValidatorsTests.BlockTitles;

public class UpdateBlockTitleValidatorTests
{
    private const long EnglishLanguageId = 2;

    private readonly UpdateBlockTitleValidator _validator = new(new UpdateBlockTitleLocalizationValidator());

    [Fact]
    public void Validate_ValidCommand_ShouldNotHaveErrors()
    {
        _validator.TestValidate(CreateCommand("Відгуки", (EnglishLanguageId, "Reviews")))
            .ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Validate_NoLocalizations_ShouldNotHaveErrors()
    {
        _validator.TestValidate(CreateCommand("Відгуки")).ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Validate_MaxLengthTitleWithOuterSpaces_ShouldNotHaveErrors()
    {
        var title = $"  {new string('a', BlockTitleConstants.TitleMaxLength)}  ";

        _validator.TestValidate(CreateCommand(title)).ShouldNotHaveAnyValidationErrors();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Validate_EmptyTitle_ShouldHaveErrorsForSourceAndLocalization(string? title)
    {
        var result = _validator.TestValidate(CreateCommand(title!, (EnglishLanguageId, title!)));

        var message = ErrorMessagesConstants.PropertyIsRequired(nameof(UpdateBlockTitleDto.Title));
        result.ShouldHaveValidationErrorFor("BlockTitle.Title").WithErrorMessage(message);
        result.ShouldHaveValidationErrorFor("BlockTitle.Localizations[0].Title").WithErrorMessage(message);
    }

    [Fact]
    public void Validate_TooLongTitle_ShouldHaveErrorsForSourceAndLocalization()
    {
        var title = new string('a', BlockTitleConstants.TitleMaxLength + 1);

        var result = _validator.TestValidate(CreateCommand(title, (EnglishLanguageId, title)));

        result.ShouldHaveValidationErrorFor("BlockTitle.Title");
        result.ShouldHaveValidationErrorFor("BlockTitle.Localizations[0].Title");
    }

    [Theory]
    [InlineData('\n')]
    [InlineData('\t')]
    [InlineData((char)0x2028)]
    public void Validate_LineBreakOrControlCharacter_ShouldHaveError(char character)
    {
        _validator.TestValidate(CreateCommand($"First{character}Second"))
            .ShouldHaveValidationErrorFor("BlockTitle.Title")
            .WithErrorMessage(BlockTitleConstants.TitleMustBeSingleLine);
    }

    [Fact]
    public void Validate_PrimaryLanguageLocalization_ShouldHaveError()
    {
        _validator.TestValidate(CreateCommand("Title", (LocalizationLanguageConstants.PrimaryLanguageId, "Title")))
            .ShouldHaveValidationErrorFor("BlockTitle.Localizations[0].LanguageId")
            .WithErrorMessage(BlockTitleConstants.LocalizationForPrimaryLanguageNotAllowed);
    }

    [Fact]
    public void Validate_DuplicateLanguages_ShouldHaveError()
    {
        _validator.TestValidate(CreateCommand("Title", (EnglishLanguageId, "One"), (EnglishLanguageId, "Two")))
            .ShouldHaveValidationErrorFor("BlockTitle.Localizations");
    }

    [Fact]
    public void Validate_NullLocalizations_ShouldHaveError()
    {
        var dto = new UpdateBlockTitleDto { Title = "Title", Localizations = null! };

        _validator.TestValidate(new UpdateBlockTitleCommand("key", dto))
            .ShouldHaveValidationErrorFor("BlockTitle.Localizations");
    }

    [Fact]
    public void Validate_NullLocalizationElement_ShouldHaveError()
    {
        var dto = new UpdateBlockTitleDto { Title = "Title", Localizations = [null!] };

        _validator.TestValidate(new UpdateBlockTitleCommand("key", dto))
            .ShouldHaveValidationErrorFor("BlockTitle.Localizations");
    }

    private static UpdateBlockTitleCommand CreateCommand(
        string title,
        params (long LanguageId, string Title)[] localizations) => new(
        "key",
        new UpdateBlockTitleDto
        {
            Title = title,
            Localizations =
            [
                .. localizations.Select(localization => new UpdateBlockTitleLocalizationDto
                {
                    LanguageId = localization.LanguageId,
                    Title = localization.Title
                })
            ]
        });
}

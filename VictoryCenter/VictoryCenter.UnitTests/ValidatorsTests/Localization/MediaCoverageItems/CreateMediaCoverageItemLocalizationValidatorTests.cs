using FluentValidation.TestHelper;
using VictoryCenter.BLL.Commands.Admin.Localization.MediaCoverageItems.Create;
using VictoryCenter.BLL.Constants;
using VictoryCenter.BLL.Constants.Localization;
using VictoryCenter.BLL.DTOs.Admin.Localization.MediaCoverageItems;
using VictoryCenter.BLL.Validators.Localization.MediaCoverageItems;

namespace VictoryCenter.UnitTests.ValidatorsTests.Localization.MediaCoverageItems;

public class CreateMediaCoverageItemLocalizationValidatorTests
{
    private readonly CreateMediaCoverageItemLocalizationValidator _validator = new();

    [Fact]
    public void Validate_NonPrimaryLanguage_ShouldNotHaveErrors()
    {
        var result = _validator.TestValidate(CreateCommand(LocalizationLanguageConstants.PrimaryLanguageId + 1));

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Validate_PrimaryLanguage_ShouldHaveError()
    {
        var result = _validator.TestValidate(CreateCommand(LocalizationLanguageConstants.PrimaryLanguageId));

        result.ShouldHaveValidationErrorFor(x => x.Localization.LanguageId)
            .WithErrorMessage(MediaCoverageItemConstants.LocalizationForPrimaryLanguageNotAllowed);
    }

    [Fact]
    public void Validate_EmptyAltText_ShouldHaveError()
    {
        var command = CreateCommand(LocalizationLanguageConstants.PrimaryLanguageId + 1) with
        {
            Localization = new CreateMediaCoverageItemLocalizationDto { EntityId = 1, LanguageId = 2, AltText = " " }
        };

        var result = _validator.TestValidate(command);

        result.ShouldHaveValidationErrorFor(x => x.Localization.AltText)
            .WithErrorMessage(ErrorMessagesConstants.PropertyIsRequired(nameof(CreateMediaCoverageItemLocalizationDto.AltText)));
    }

    private static CreateMediaCoverageItemLocalizationCommand CreateCommand(long languageId) => new(
        new CreateMediaCoverageItemLocalizationDto
        {
            EntityId = 1,
            LanguageId = languageId,
            AltText = "English alt text"
        });
}

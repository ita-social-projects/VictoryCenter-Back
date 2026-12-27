using FluentValidation.TestHelper;
using VictoryCenter.BLL.Commands.Admin.Localization.ScientificPublications.Create;
using VictoryCenter.BLL.Commands.Admin.Localization.ScientificPublications.Update;
using VictoryCenter.BLL.Constants;
using VictoryCenter.BLL.Constants.Localization;
using VictoryCenter.BLL.DTOs.Admin.Localization.ScientificPublications;
using VictoryCenter.BLL.Validators.Localization.ScientificPublications;

namespace VictoryCenter.UnitTests.ValidatorsTests.Localization.ScientificPublications;

public class ScientificPublicationLocalizationValidatorTests
{
    private readonly CreateScientificPublicationLocalizationValidator _createValidator = new();
    private readonly UpdateScientificPublicationLocalizationValidator _updateValidator = new();

    [Fact]
    public void Create_ValidModel_ShouldNotHaveErrors()
    {
        _createValidator.TestValidate(Create(entityId: 1, languageId: 2, "Title", "Description"))
            .ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Create_PrimaryLanguage_ShouldHaveError()
    {
        _createValidator.TestValidate(Create(1, LocalizationLanguageConstants.PrimaryLanguageId, "Title", "Description"))
            .ShouldHaveValidationErrorFor(x => x.Localization.LanguageId)
            .WithErrorMessage(ScientificPublicationConstants.LocalizationForPrimaryLanguageNotAllowed);
    }

    [Theory]
    [InlineData(0, 2)]
    [InlineData(1, 0)]
    [InlineData(-1, 2)]
    public void Create_NonPositiveIds_ShouldHaveError(long entityId, long languageId)
    {
        Assert.False(_createValidator.TestValidate(Create(entityId, languageId, "Title", "Description")).IsValid);
    }

    [Theory]
    [InlineData("", "Description")]
    [InlineData("  ", "Description")]
    [InlineData("Title", "")]
    [InlineData("Title", "  ")]
    public void Create_BlankText_ShouldHaveError(string title, string description)
    {
        Assert.False(_createValidator.TestValidate(Create(1, 2, title, description)).IsValid);
    }

    [Fact]
    public void Create_TextOverMaximum_ShouldHaveError()
    {
        var longTitle = new string('a', ScientificPublicationConstants.TitleMaxLength + 1);
        var longDescription = new string('a', ScientificPublicationConstants.DescriptionMaxLength + 1);

        _createValidator.TestValidate(Create(1, 2, longTitle, "Description"))
            .ShouldHaveValidationErrorFor(x => x.Localization.Title);
        _createValidator.TestValidate(Create(1, 2, "Title", longDescription))
            .ShouldHaveValidationErrorFor(x => x.Localization.Description);
    }

    [Fact]
    public void Update_ValidModel_ShouldNotHaveErrors()
    {
        _updateValidator.TestValidate(Update(1, 2, "Title", "Description")).ShouldNotHaveAnyValidationErrors();
    }

    [Theory]
    [InlineData(0, 2, "Title", "Description")]
    [InlineData(1, 0, "Title", "Description")]
    [InlineData(1, 2, "", "Description")]
    [InlineData(1, 2, "Title", " ")]
    public void Update_InvalidModel_ShouldHaveError(long entityId, long languageId, string title, string description)
    {
        Assert.False(_updateValidator.TestValidate(Update(entityId, languageId, title, description)).IsValid);
    }

    private static CreateScientificPublicationLocalizationCommand Create(
        long entityId, long languageId, string title, string description) =>
        new(new CreateScientificPublicationLocalizationDto
        {
            EntityId = entityId,
            LanguageId = languageId,
            Title = title,
            Description = description
        });

    private static UpdateScientificPublicationLocalizationCommand Update(
        long entityId, long languageId, string title, string description) =>
        new(entityId, languageId, new UpdateScientificPublicationLocalizationDto { Title = title, Description = description });
}

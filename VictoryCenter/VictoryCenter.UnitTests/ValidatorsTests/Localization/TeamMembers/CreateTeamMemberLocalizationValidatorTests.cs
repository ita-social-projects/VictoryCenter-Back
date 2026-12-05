using FluentValidation.TestHelper;
using VictoryCenter.BLL.Commands.Admin.Localization.TeamMembers.Create;
using VictoryCenter.BLL.Constants;
using VictoryCenter.BLL.Constants.Localization;
using VictoryCenter.BLL.DTOs.Admin.Localization.TeamMembers;
using VictoryCenter.BLL.Validators.Localization.TeamMembers;

namespace VictoryCenter.UnitTests.ValidatorsTests.Localization.TeamMembers;

public class CreateTeamMemberLocalizationValidatorTests
{
    private readonly CreateTeamMemberLocalizationValidator _validator;

    public CreateTeamMemberLocalizationValidatorTests()
    {
        _validator = new CreateTeamMemberLocalizationValidator(new BaseTeamMemberLocalizationValidator());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Validate_ShouldHaveError_When_LanguageIdIsNotPositive(long invalidLanguageId)
    {
        var command = new CreateTeamMemberLocalizationCommand(
            new CreateTeamMemberLocalizationDto
            {
                EntityId = 1,
                LanguageId = invalidLanguageId,
                FullName = "Valid Name",
                Description = "Valid description here"
            });

        var result = _validator.TestValidate(command);

        result.ShouldHaveValidationErrorFor(x => x.CreateTeamMemberLocalizationDto.LanguageId)
            .WithErrorMessage(ErrorMessagesConstants.PropertyMustBePositive(nameof(CreateTeamMemberLocalizationDto.LanguageId)));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Validate_ShouldHaveError_When_TeamMemberIdIsNotPositive(long invalidEntityId)
    {
        var command = new CreateTeamMemberLocalizationCommand(
            new CreateTeamMemberLocalizationDto
            {
                EntityId = invalidEntityId,
                LanguageId = 1,
                FullName = "Valid Name",
                Description = "Valid description here"
            });

        var result = _validator.TestValidate(command);

        result.ShouldHaveValidationErrorFor(x => x.CreateTeamMemberLocalizationDto.EntityId)
            .WithErrorMessage(ErrorMessagesConstants.PropertyMustBePositive(nameof(CreateTeamMemberLocalizationDto.EntityId)));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData(null)]
    public void Validate_ShouldHaveError_When_FullNameIsEmpty(string? invalidFullName)
    {
        var command = new CreateTeamMemberLocalizationCommand(
            new CreateTeamMemberLocalizationDto
                {
                    EntityId = 1,
                    LanguageId = 1,
                    FullName = invalidFullName!,
                    Description = "Valid description here"
                });

        var result = _validator.TestValidate(command);

        result.ShouldHaveValidationErrorFor(x => x.CreateTeamMemberLocalizationDto.FullName)
            .WithErrorMessage(ErrorMessagesConstants.PropertyIsRequired(nameof(CreateTeamMemberLocalizationDto.FullName)));
    }

    [Theory]
    [InlineData("A")]
    public void Validate_ShouldHaveError_When_FullNameTooShort(string invalidFullName)
    {
        var command = new CreateTeamMemberLocalizationCommand(
            new CreateTeamMemberLocalizationDto
                {
                    EntityId = 1,
                    LanguageId = 1,
                    FullName = invalidFullName,
                    Description = "Valid description here"
                });

        var result = _validator.TestValidate(command);

        result.ShouldHaveValidationErrorFor(x => x.CreateTeamMemberLocalizationDto.FullName)
            .WithErrorMessage(ErrorMessagesConstants.PropertyMustHaveAMinimumLengthOfNCharacters(
                nameof(CreateTeamMemberLocalizationDto.FullName),
                TeamMemberLocalizationConstants.FullNameMinLength));
    }

    [Fact]
    public void Validate_ShouldHaveError_When_FullNameTooLong()
    {
        var longName = new string('A', TeamMemberLocalizationConstants.FullNameMaxLength + 1);

        var command = new CreateTeamMemberLocalizationCommand(
            new CreateTeamMemberLocalizationDto
                {
                    EntityId = 1,
                    LanguageId = 1,
                    FullName = longName,
                    Description = "Valid description here"
                });

        var result = _validator.TestValidate(command);

        result.ShouldHaveValidationErrorFor(x => x.CreateTeamMemberLocalizationDto.FullName)
            .WithErrorMessage(ErrorMessagesConstants.PropertyMustHaveAMaximumLengthOfNCharacters(
                nameof(CreateTeamMemberLocalizationDto.FullName),
                TeamMemberLocalizationConstants.FullNameMaxLength));
    }

    [Fact]
    public void Validate_ShouldHaveError_When_DescriptionTooShort()
    {
        var shortDescription = new string('A', TeamMemberLocalizationConstants.DescriptionNameMinLength - 1);

        var command = new CreateTeamMemberLocalizationCommand(
            new CreateTeamMemberLocalizationDto
                {
                    EntityId = 1,
                    LanguageId = 1,
                    FullName = "Valid Name",
                    Description = shortDescription
                });

        var result = _validator.TestValidate(command);

        result.ShouldHaveValidationErrorFor(x => x.CreateTeamMemberLocalizationDto.Description)
            .WithErrorMessage(ErrorMessagesConstants.PropertyMustHaveAMinimumVisibleLengthOfNCharacters(
                nameof(CreateTeamMemberLocalizationDto.Description),
                TeamMemberLocalizationConstants.DescriptionNameMinLength));
    }

    [Fact]
    public void Validate_ShouldHaveError_When_DescriptionTooLong()
    {
        var longDescription = new string('A', TeamMemberLocalizationConstants.DescriptionNameMaxLength + 1);

        var command = new CreateTeamMemberLocalizationCommand(
            new CreateTeamMemberLocalizationDto
                {
                    EntityId = 1,
                    LanguageId = 1,
                    FullName = "Valid Name",
                    Description = longDescription
                });

        var result = _validator.TestValidate(command);

        result.ShouldHaveValidationErrorFor(x => x.CreateTeamMemberLocalizationDto.Description)
            .WithErrorMessage(ErrorMessagesConstants.PropertyMustHaveAMaximumVisibleLengthOfNCharacters(
                nameof(CreateTeamMemberLocalizationDto.Description), TeamMemberLocalizationConstants.DescriptionNameMaxLength));
    }

    [Fact]
    public void Validate_ShouldNotHaveError_When_DtoIsValid()
    {
        var command = new CreateTeamMemberLocalizationCommand(
            new CreateTeamMemberLocalizationDto
                {
                    EntityId = 1,
                    LanguageId = 1,
                    FullName = "Valid FullName",
                    Description = "This is a sufficiently long and valid description."
                });

        var result = _validator.TestValidate(command);

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Description_WhenLinkHasLongUrl_CountsOnlyVisibleText()
    {
        var link = $"<a href=\"https://example.com/{new string('x', 2000)}\" target=\"_blank\" rel=\"noopener noreferrer\">A</a>";
        var command = CreateCommand(
            $"<p>{new string('A', TeamMemberLocalizationConstants.DescriptionNameMaxLength - 1)}{link}</p>");

        var result = _validator.TestValidate(command);

        result.ShouldNotHaveValidationErrorFor(x => x.CreateTeamMemberLocalizationDto.Description);
    }

    [Fact]
    public void Description_WhenRawHtmlIsTooLong_HasValidationError()
    {
        var command = CreateCommand(
            $"<p><a href=\"https://example.com/{new string('x', 9000)}\">ok text here</a></p>");

        var result = _validator.TestValidate(command);

        result.ShouldHaveValidationErrorFor(x => x.CreateTeamMemberLocalizationDto.Description);
    }

    [Fact]
    public void Description_WhenLinkTextExceedsMaximum_HasValidationError()
    {
        var command = CreateCommand(
            $"<p><a href=\"https://example.com\">{new string('A', TeamMemberLocalizationConstants.DescriptionNameMaxLength + 1)}</a></p>");

        var result = _validator.TestValidate(command);

        result.ShouldHaveValidationErrorFor(x => x.CreateTeamMemberLocalizationDto.Description);
    }

    private static CreateTeamMemberLocalizationCommand CreateCommand(string description)
    {
        return new CreateTeamMemberLocalizationCommand(
            new CreateTeamMemberLocalizationDto
            {
                EntityId = 1,
                LanguageId = 1,
                FullName = "Valid Name",
                Description = description
            });
    }
}

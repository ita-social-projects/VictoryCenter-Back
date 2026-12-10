using FluentValidation.TestHelper;
using VictoryCenter.BLL.Commands.Admin.SectionVisibility.Update;
using VictoryCenter.BLL.DTOs.Common.SectionVisibility;
using VictoryCenter.BLL.Validators.SectionVisibility;
using VictoryCenter.DAL.Enums;

namespace VictoryCenter.UnitTests.ValidatorsTests.SectionVisibility;

public class UpdateSectionVisibilityCommandValidatorTests
{
    private readonly UpdateSectionVisibilityCommandValidator _validator = new();

    [Theory]
    [InlineData(PublicSection.EventsAndNews, true)]
    [InlineData(PublicSection.History, false)]
    public void Validate_ValidCommand_HasNoErrors(PublicSection section, bool isHidden)
    {
        var result = _validator.TestValidate(
            new UpdateSectionVisibilityCommand(section, new UpdateSectionVisibilityDto { IsHidden = isHidden }));

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Validate_UnknownSection_HasError()
    {
        var result = _validator.TestValidate(
            new UpdateSectionVisibilityCommand((PublicSection)999, new UpdateSectionVisibilityDto { IsHidden = true }));

        result.ShouldHaveValidationErrorFor(x => x.Section);
    }

    [Fact]
    public void Validate_MissingIsHidden_HasError()
    {
        var result = _validator.TestValidate(
            new UpdateSectionVisibilityCommand(PublicSection.History, new UpdateSectionVisibilityDto()));

        result.ShouldHaveValidationErrorFor(x => x.Dto.IsHidden);
    }
}

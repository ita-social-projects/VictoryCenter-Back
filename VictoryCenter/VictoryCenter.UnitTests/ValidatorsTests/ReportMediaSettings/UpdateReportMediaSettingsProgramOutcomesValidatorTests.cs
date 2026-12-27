using System.Globalization;
using FluentValidation.TestHelper;
using VictoryCenter.BLL.Commands.Admin.ReportMediaSettings.UpdateReportMediaSettings;
using VictoryCenter.BLL.Constants;
using VictoryCenter.BLL.DTOs.Admin.ReportMediaSettings;
using VictoryCenter.BLL.Validators.ReportMediaSettings.Commands;

namespace VictoryCenter.UnitTests.ValidatorsTests.ReportMediaSettings;

public class UpdateReportMediaSettingsProgramOutcomesValidatorTests
{
    private readonly UpdateReportMediaSettingsCommandValidator _validator = new();

    [Fact]
    public void Validate_ProgramOutcomesNull_ShouldNotHaveValidationErrors()
    {
        var result = _validator.TestValidate(CreateCommand(null));

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Validate_AllOutcomeValuesNull_ShouldNotHaveValidationErrors()
    {
        var result = _validator.TestValidate(CreateCommand(new ProgramOutcomesDto()));

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Validate_AllOutcomeValuesValid_ShouldNotHaveValidationErrors()
    {
        var outcomes = new ProgramOutcomesDto
        {
            EventsConductedCount = 34,
            AvgDistressBefore = 6.8m,
            AvgDistressAfter = 4.1m,
            DistressChangePercent = -39.7m,
            NpsPromotersPercent = 70m,
            NpsPassivesPercent = 20m,
            NpsDetractorsPercent = 10m,
            NpsScore = 60m
        };

        var result = _validator.TestValidate(CreateCommand(outcomes));

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Theory]
    [InlineData(0, true)]
    [InlineData(int.MaxValue, true)]
    [InlineData(-1, false)]
    public void Validate_EventsConductedCount_ShouldRespectMinimum(int value, bool isValid)
    {
        var result = _validator.TestValidate(CreateCommand(new ProgramOutcomesDto { EventsConductedCount = value }));

        AssertValidity(result, x => x.Dto.ProgramOutcomes!.EventsConductedCount, isValid);
    }

    [Theory]
    [InlineData("0", true)]
    [InlineData("10", true)]
    [InlineData("6.8", true)]
    [InlineData("-0.1", false)]
    [InlineData("10.1", false)]
    [InlineData("6.85", false)]
    public void Validate_AvgDistressBefore_ShouldRespectScaleAndPrecision(string value, bool isValid)
    {
        var result = _validator.TestValidate(CreateCommand(new ProgramOutcomesDto { AvgDistressBefore = Parse(value) }));

        AssertValidity(result, x => x.Dto.ProgramOutcomes!.AvgDistressBefore, isValid);
    }

    [Theory]
    [InlineData("0", true)]
    [InlineData("10", true)]
    [InlineData("-0.1", false)]
    [InlineData("10.1", false)]
    [InlineData("4.15", false)]
    public void Validate_AvgDistressAfter_ShouldRespectScaleAndPrecision(string value, bool isValid)
    {
        var result = _validator.TestValidate(CreateCommand(new ProgramOutcomesDto { AvgDistressAfter = Parse(value) }));

        AssertValidity(result, x => x.Dto.ProgramOutcomes!.AvgDistressAfter, isValid);
    }

    [Theory]
    [InlineData("-100", true)]
    [InlineData("-39.7", true)]
    [InlineData("0", true)]
    [InlineData("25.5", true)]
    [InlineData("999.9", true)]
    [InlineData("-100.1", false)]
    [InlineData("1000", false)]
    [InlineData("-39.75", false)]
    public void Validate_DistressChangePercent_ShouldAcceptSignedValuesInRange(string value, bool isValid)
    {
        var result = _validator.TestValidate(CreateCommand(new ProgramOutcomesDto { DistressChangePercent = Parse(value) }));

        AssertValidity(result, x => x.Dto.ProgramOutcomes!.DistressChangePercent, isValid);
    }

    [Theory]
    [InlineData("0", true)]
    [InlineData("100", true)]
    [InlineData("33.3", true)]
    [InlineData("-0.1", false)]
    [InlineData("100.1", false)]
    [InlineData("33.33", false)]
    public void Validate_NpsPercentages_ShouldBeBetweenZeroAndHundred(string value, bool isValid)
    {
        var parsed = Parse(value);
        var outcomes = new ProgramOutcomesDto
        {
            NpsPromotersPercent = parsed,
            NpsPassivesPercent = parsed,
            NpsDetractorsPercent = parsed
        };

        var result = _validator.TestValidate(CreateCommand(outcomes));

        AssertValidity(result, x => x.Dto.ProgramOutcomes!.NpsPromotersPercent, isValid);
        AssertValidity(result, x => x.Dto.ProgramOutcomes!.NpsPassivesPercent, isValid);
        AssertValidity(result, x => x.Dto.ProgramOutcomes!.NpsDetractorsPercent, isValid);
    }

    [Theory]
    [InlineData("-100", true)]
    [InlineData("-15.5", true)]
    [InlineData("0", true)]
    [InlineData("100", true)]
    [InlineData("-100.1", false)]
    [InlineData("100.1", false)]
    [InlineData("60.25", false)]
    public void Validate_NpsScore_ShouldBeBetweenMinusHundredAndHundred(string value, bool isValid)
    {
        var result = _validator.TestValidate(CreateCommand(new ProgramOutcomesDto { NpsScore = Parse(value) }));

        AssertValidity(result, x => x.Dto.ProgramOutcomes!.NpsScore, isValid);
    }

    [Fact]
    public void Validate_NpsPercentagesNotSummingToHundred_ShouldNotHaveValidationErrors()
    {
        var outcomes = new ProgramOutcomesDto
        {
            NpsPromotersPercent = 70m,
            NpsPassivesPercent = 20m,
            NpsDetractorsPercent = 5m,
            NpsScore = 99m
        };

        var result = _validator.TestValidate(CreateCommand(outcomes));

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Validate_OutOfRangeValue_ShouldReturnRangeMessage()
    {
        var result = _validator.TestValidate(CreateCommand(new ProgramOutcomesDto { DistressChangePercent = 1000m }));

        result.ShouldHaveValidationErrorFor(x => x.Dto.ProgramOutcomes!.DistressChangePercent)
            .WithErrorMessage(ErrorMessagesConstants.PropertyMustBeBetween(
                nameof(ProgramOutcomesDto.DistressChangePercent),
                ReportProgramOutcomesConstants.DistressChangePercentMin,
                ReportProgramOutcomesConstants.DistressChangePercentMax));
    }

    [Fact]
    public void Validate_ParticipantsCaptionOf35Characters_ShouldNotHaveValidationError()
    {
        var command = CreateCommand(null);
        command.Dto.ChangedLivesBlock = command.Dto.ChangedLivesBlock with
        {
            Title = "учасників, які вже пройшли програми"
        };

        var result = _validator.TestValidate(command);

        result.ShouldNotHaveValidationErrorFor(x => x.Dto.ChangedLivesBlock.Title);
    }

    private static decimal Parse(string value) => decimal.Parse(value, CultureInfo.InvariantCulture);

    private static void AssertValidity<TProperty>(
        TestValidationResult<UpdateReportMediaSettingsCommand> result,
        System.Linq.Expressions.Expression<Func<UpdateReportMediaSettingsCommand, TProperty>> property,
        bool isValid)
    {
        if (isValid)
        {
            result.ShouldNotHaveValidationErrorFor(property);
        }
        else
        {
            result.ShouldHaveValidationErrorFor(property);
        }
    }

    private static UpdateReportMediaSettingsCommand CreateCommand(ProgramOutcomesDto? outcomes)
    {
        return new UpdateReportMediaSettingsCommand(new UpdateReportMediaSettingsDto
        {
            ChangedLivesBlock = new UpdateChangedLivesBlockDto
            {
                Title = "Valid Title",
                TitleEn = "Valid Title",
                ChangedLives = 1000,
                ImageId = 1
            },
            CollectedFundsBlock = new UpdateCollectedFundsBlockDto
            {
                Title = "Valid Title",
                TitleEn = "Valid Title",
                ImageId = 2
            },
            ProgramOutcomes = outcomes
        });
    }
}

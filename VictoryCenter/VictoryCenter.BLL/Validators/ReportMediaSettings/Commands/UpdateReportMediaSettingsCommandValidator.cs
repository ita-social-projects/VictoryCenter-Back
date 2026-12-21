using System.Linq.Expressions;
using FluentValidation;
using VictoryCenter.BLL.Commands.Admin.ReportMediaSettings.UpdateReportMediaSettings;
using VictoryCenter.BLL.Constants;
using VictoryCenter.BLL.DTOs.Admin.ReportMediaSettings;
using VictoryCenter.BLL.Helpers;

namespace VictoryCenter.BLL.Validators.ReportMediaSettings.Commands;

public class UpdateReportMediaSettingsCommandValidator : AbstractValidator<UpdateReportMediaSettingsCommand>
{
    public UpdateReportMediaSettingsCommandValidator()
    {
        RuleFor(x => x.Dto.ChangedLivesBlock.Title)
            .NotEmpty()
            .WithMessage(ErrorMessagesConstants.PropertyIsRequired(nameof(UpdateChangedLivesBlockDto.Title)))
            .MinimumLength(ChangedLivesBlockConstants.TitleMinLength)
            .WithMessage(ErrorMessagesConstants.PropertyMustHaveAMinimumLengthOfNCharacters(
                nameof(UpdateChangedLivesBlockDto.Title), ChangedLivesBlockConstants.TitleMinLength))
            .MaximumLength(ChangedLivesBlockConstants.TitleMaxLength)
            .WithMessage(ErrorMessagesConstants.PropertyMustHaveAMaximumLengthOfNCharacters(
                nameof(UpdateChangedLivesBlockDto.Title), ChangedLivesBlockConstants.TitleMaxLength));

        RuleFor(x => x.Dto.ChangedLivesBlock.TitleEn)
            .NotEmpty()
            .WithMessage(ErrorMessagesConstants.PropertyIsRequired(nameof(UpdateChangedLivesBlockDto.TitleEn)))
            .MinimumLength(ChangedLivesBlockConstants.TitleMinLength)
            .WithMessage(ErrorMessagesConstants.PropertyMustHaveAMinimumLengthOfNCharacters(
                nameof(UpdateChangedLivesBlockDto.TitleEn), ChangedLivesBlockConstants.TitleMinLength))
            .MaximumLength(ChangedLivesBlockConstants.TitleMaxLength)
            .WithMessage(ErrorMessagesConstants.PropertyMustHaveAMaximumLengthOfNCharacters(
                nameof(UpdateChangedLivesBlockDto.TitleEn), ChangedLivesBlockConstants.TitleMaxLength));

        RuleFor(x => x.Dto.ChangedLivesBlock.ChangedLives)
            .NotNull()
            .WithMessage(ErrorMessagesConstants.PropertyIsRequired(nameof(UpdateChangedLivesBlockDto.ChangedLives)))
            .GreaterThanOrEqualTo(ChangedLivesBlockConstants.ChangeLivesMinDigits)
            .WithMessage(ErrorMessagesConstants.PropertyMustBeGreaterThanOrEqualToN(
                nameof(UpdateChangedLivesBlockDto.ChangedLives), ChangedLivesBlockConstants.ChangeLivesMinDigits))
            .Must((command, value) => ValidationHelpers.HaveMaximumDigitsInt(ChangedLivesBlockConstants.ChangeLivesMaxDigits)(value))
            .WithMessage(ErrorMessagesConstants.PropertyMustBeLessThanOrEqualToN(
                nameof(UpdateChangedLivesBlockDto.ChangedLives), ChangedLivesBlockConstants.ChangeLivesMaxDigits));

        RuleFor(x => x.Dto.ChangedLivesBlock.ImageId)
            .GreaterThan(0).WithMessage(ErrorMessagesConstants.PropertyMustBePositive(nameof(UpdateChangedLivesBlockDto.ImageId)));

        RuleFor(x => x.Dto.CollectedFundsBlock.Title)
            .NotEmpty()
            .WithMessage(ErrorMessagesConstants.PropertyIsRequired(nameof(UpdateCollectedFundsBlockDto.Title)))
            .MinimumLength(CollectedFundsBlockConstants.TitleMinLength)
            .WithMessage(ErrorMessagesConstants.PropertyMustHaveAMinimumLengthOfNCharacters(
                nameof(UpdateCollectedFundsBlockDto.Title), CollectedFundsBlockConstants.TitleMinLength))
            .MaximumLength(CollectedFundsBlockConstants.TitleMaxLength)
            .WithMessage(ErrorMessagesConstants.PropertyMustHaveAMaximumLengthOfNCharacters(
                nameof(UpdateCollectedFundsBlockDto.Title), CollectedFundsBlockConstants.TitleMaxLength));

        RuleFor(x => x.Dto.CollectedFundsBlock.TitleEn)
            .NotEmpty()
            .WithMessage(ErrorMessagesConstants.PropertyIsRequired(nameof(UpdateCollectedFundsBlockDto.TitleEn)))
            .MinimumLength(CollectedFundsBlockConstants.TitleMinLength)
            .WithMessage(ErrorMessagesConstants.PropertyMustHaveAMinimumLengthOfNCharacters(
                nameof(UpdateCollectedFundsBlockDto.TitleEn), CollectedFundsBlockConstants.TitleMinLength))
            .MaximumLength(CollectedFundsBlockConstants.TitleMaxLength)
            .WithMessage(ErrorMessagesConstants.PropertyMustHaveAMaximumLengthOfNCharacters(
                nameof(UpdateCollectedFundsBlockDto.TitleEn), CollectedFundsBlockConstants.TitleMaxLength));

        RuleFor(x => x.Dto.CollectedFundsBlock.ImageId)
            .GreaterThan(0).WithMessage(ErrorMessagesConstants.PropertyMustBePositive(nameof(UpdateCollectedFundsBlockDto.ImageId)));

        When(x => x.Dto.ProgramOutcomes != null, () =>
        {
            RuleFor(x => x.Dto.ProgramOutcomes!.EventsConductedCount)
                .GreaterThanOrEqualTo(ReportProgramOutcomesConstants.CountMinValue)
                .WithMessage(ErrorMessagesConstants.PropertyMustBeGreaterThanOrEqualToN(
                    nameof(ProgramOutcomesDto.EventsConductedCount), ReportProgramOutcomesConstants.CountMinValue));

            RuleForMetric(
                x => x.Dto.ProgramOutcomes!.AvgDistressBefore,
                nameof(ProgramOutcomesDto.AvgDistressBefore),
                ReportProgramOutcomesConstants.DistressScaleMin,
                ReportProgramOutcomesConstants.DistressScaleMax);

            RuleForMetric(
                x => x.Dto.ProgramOutcomes!.AvgDistressAfter,
                nameof(ProgramOutcomesDto.AvgDistressAfter),
                ReportProgramOutcomesConstants.DistressScaleMin,
                ReportProgramOutcomesConstants.DistressScaleMax);

            RuleForMetric(
                x => x.Dto.ProgramOutcomes!.DistressChangePercent,
                nameof(ProgramOutcomesDto.DistressChangePercent),
                ReportProgramOutcomesConstants.DistressChangePercentMin,
                ReportProgramOutcomesConstants.DistressChangePercentMax);

            RuleForMetric(
                x => x.Dto.ProgramOutcomes!.NpsPromotersPercent,
                nameof(ProgramOutcomesDto.NpsPromotersPercent),
                ReportProgramOutcomesConstants.PercentMin,
                ReportProgramOutcomesConstants.PercentMax);

            RuleForMetric(
                x => x.Dto.ProgramOutcomes!.NpsPassivesPercent,
                nameof(ProgramOutcomesDto.NpsPassivesPercent),
                ReportProgramOutcomesConstants.PercentMin,
                ReportProgramOutcomesConstants.PercentMax);

            RuleForMetric(
                x => x.Dto.ProgramOutcomes!.NpsDetractorsPercent,
                nameof(ProgramOutcomesDto.NpsDetractorsPercent),
                ReportProgramOutcomesConstants.PercentMin,
                ReportProgramOutcomesConstants.PercentMax);

            RuleForMetric(
                x => x.Dto.ProgramOutcomes!.NpsScore,
                nameof(ProgramOutcomesDto.NpsScore),
                ReportProgramOutcomesConstants.NpsScoreMin,
                ReportProgramOutcomesConstants.NpsScoreMax);
        });
    }

    private void RuleForMetric(
        Expression<Func<UpdateReportMediaSettingsCommand, decimal?>> selector,
        string propertyName,
        decimal min,
        decimal max)
    {
        RuleFor(selector)
            .InclusiveBetween(min, max)
            .WithMessage(ErrorMessagesConstants.PropertyMustBeBetween(propertyName, min, max))
            .PrecisionScale(
                ReportProgramOutcomesConstants.MetricPrecision,
                ReportProgramOutcomesConstants.MetricScale,
                true)
            .WithMessage(ErrorMessagesConstants.PropertyMustBeInAValidFormat(
                propertyName,
                ReportProgramOutcomesConstants.MetricFormat));
    }
}

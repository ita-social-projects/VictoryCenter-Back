using FluentValidation;
using VictoryCenter.BLL.Constants;
using VictoryCenter.BLL.DTOs.Admin.MediaCoverageItems;

namespace VictoryCenter.BLL.Validators.MediaCoverageItems;

public class BaseMediaCoverageItemValidator : AbstractValidator<CreateMediaCoverageItemDto>
{
    public BaseMediaCoverageItemValidator()
    {
        RuleFor(dto => dto.ImageId)
            .GreaterThan(0)
            .WithMessage(ErrorMessagesConstants.PropertyMustBePositive(
                nameof(CreateMediaCoverageItemDto.ImageId)));

        RuleFor(dto => dto.ExternalUrl)
            .Must(url => !string.IsNullOrWhiteSpace(url))
            .WithMessage(ErrorMessagesConstants.PropertyIsRequired(
                nameof(CreateMediaCoverageItemDto.ExternalUrl)))
            .Must(url => string.IsNullOrWhiteSpace(url)
                || url.Trim().Length <= MediaCoverageItemConstants.ExternalUrlMaxLength)
            .WithMessage(ErrorMessagesConstants.PropertyMustHaveAMaximumLengthOfNCharacters(
                nameof(CreateMediaCoverageItemDto.ExternalUrl),
                MediaCoverageItemConstants.ExternalUrlMaxLength))
            .Must(url => string.IsNullOrWhiteSpace(url) || MediaCoverageItemConstants.IsSafeExternalUrl(url))
            .WithMessage(MediaCoverageItemConstants.ExternalUrlMustBeHttpOrHttps);

        RuleFor(dto => dto.AltText)
            .MediaCoverageAltText(nameof(CreateMediaCoverageItemDto.AltText));

        RuleFor(dto => dto.Status)
            .IsInEnum()
            .WithMessage(ErrorMessagesConstants.UnknownStatusValue);
    }
}

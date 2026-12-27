using FluentValidation;
using VictoryCenter.BLL.Constants;
using VictoryCenter.BLL.DTOs.Admin.ScientificPublications;

namespace VictoryCenter.BLL.Validators.ScientificPublications;

public class BaseScientificPublicationValidator : AbstractValidator<CreateScientificPublicationDto>
{
    public BaseScientificPublicationValidator()
    {
        RuleFor(dto => dto.Title)
            .ScientificPublicationTitle(nameof(CreateScientificPublicationDto.Title));

        RuleFor(dto => dto.Description)
            .ScientificPublicationDescription(nameof(CreateScientificPublicationDto.Description));

        RuleFor(dto => dto.ExternalUrl)
            .Must(url => url!.Trim().Length <= ScientificPublicationConstants.ExternalUrlMaxLength)
            .WithMessage(ErrorMessagesConstants.PropertyMustHaveAMaximumLengthOfNCharacters(
                nameof(CreateScientificPublicationDto.ExternalUrl),
                ScientificPublicationConstants.ExternalUrlMaxLength))
            .Must(url => ScientificPublicationConstants.IsSafeExternalUrl(url))
            .WithMessage(ScientificPublicationConstants.ExternalUrlMustBeHttpOrHttps)
            .When(dto => !string.IsNullOrWhiteSpace(dto.ExternalUrl));

        RuleFor(dto => dto.File)
            .Must(file => file!.Length > 0)
            .WithMessage(PdfReportConstants.FileCannotBeEmpty)
            .Must(file => file!.Length <= PdfReportConstants.MaxPdfSizeInBytes)
            .WithMessage(string.Format(PdfReportConstants.FileTooLarge, PdfReportConstants.MaxPdfSizeInMb))
            .Must(file => string.Equals(file!.ContentType, PdfReportConstants.PdfMimeType, StringComparison.OrdinalIgnoreCase))
            .WithMessage(PdfReportConstants.FileMustBePdf)
            .When(dto => dto.File is not null);

        RuleFor(dto => dto.Status)
            .IsInEnum()
            .WithMessage(ErrorMessagesConstants.UnknownStatusValue);
    }
}

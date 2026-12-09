using FluentValidation.TestHelper;
using Microsoft.AspNetCore.Http;
using Moq;
using VictoryCenter.BLL.Commands.Admin.ScientificPublications.Create;
using VictoryCenter.BLL.Commands.Admin.ScientificPublications.Reorder;
using VictoryCenter.BLL.Commands.Admin.ScientificPublications.Update;
using VictoryCenter.BLL.Commands.Admin.ScientificPublications.UpdateStatus;
using VictoryCenter.BLL.Constants;
using VictoryCenter.BLL.DTOs.Admin.ScientificPublications;
using VictoryCenter.BLL.Validators.ScientificPublications;
using VictoryCenter.DAL.Enums;

namespace VictoryCenter.UnitTests.ValidatorsTests.ScientificPublications;

public class ScientificPublicationValidatorTests
{
    private readonly BaseScientificPublicationValidator _baseValidator = new();

    [Fact]
    public void Base_ValidModel_ShouldNotHaveErrors()
    {
        _baseValidator.TestValidate(ValidDto()).ShouldNotHaveAnyValidationErrors();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Base_BlankTitle_ShouldHaveRequiredError(string? title)
    {
        _baseValidator.TestValidate(ValidDto() with { Title = title! })
            .ShouldHaveValidationErrorFor(x => x.Title)
            .WithErrorMessage(ErrorMessagesConstants.PropertyIsRequired(nameof(CreateScientificPublicationDto.Title)));
    }

    [Fact]
    public void Base_TitleLongerThanMaximum_ShouldHaveError_AndExactMaximumIsAccepted()
    {
        var max = ScientificPublicationConstants.TitleMaxLength;

        _baseValidator.TestValidate(ValidDto() with { Title = new string('a', max) }).ShouldNotHaveValidationErrorFor(x => x.Title);
        _baseValidator.TestValidate(ValidDto() with { Title = new string('a', max + 1) }).ShouldHaveValidationErrorFor(x => x.Title);
        _baseValidator.TestValidate(ValidDto() with { Title = " " + new string('a', max) + " " }).ShouldNotHaveValidationErrorFor(x => x.Title);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("  ")]
    public void Base_BlankDescription_ShouldHaveRequiredError(string? description)
    {
        _baseValidator.TestValidate(ValidDto() with { Description = description! })
            .ShouldHaveValidationErrorFor(x => x.Description);
    }

    [Fact]
    public void Base_DescriptionLongerThanMaximum_ShouldHaveError()
    {
        var tooLong = new string('a', ScientificPublicationConstants.DescriptionMaxLength + 1);

        _baseValidator.TestValidate(ValidDto() with { Description = tooLong }).ShouldHaveValidationErrorFor(x => x.Description);
    }

    [Theory]
    [InlineData("javascript:alert(1)")]
    [InlineData("data:text/html;base64,PHNjcmlwdD4=")]
    [InlineData("vbscript:msgbox(1)")]
    [InlineData("ftp://example.com/file")]
    [InlineData("file:///etc/passwd")]
    [InlineData("/relative/path")]
    [InlineData("//example.com/path")]
    [InlineData("example.com/article")]
    [InlineData("https://user:password@example.com/article")]
    public void Base_UnsafeExternalUrl_ShouldHaveError(string url)
    {
        _baseValidator.TestValidate(ValidDto() with { ExternalUrl = url })
            .ShouldHaveValidationErrorFor(x => x.ExternalUrl)
            .WithErrorMessage(ScientificPublicationConstants.ExternalUrlMustBeHttpOrHttps);
    }

    [Theory]
    [InlineData("https://example.com/paper.pdf")]
    [InlineData("http://example.com/paper?id=1#section")]
    [InlineData("  https://example.com/padded  ")]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Base_SafeOrBlankExternalUrl_ShouldNotHaveError(string? url)
    {
        _baseValidator.TestValidate(ValidDto() with { ExternalUrl = url }).ShouldNotHaveValidationErrorFor(x => x.ExternalUrl);
    }

    [Fact]
    public void Base_ExternalUrlTooLong_ShouldHaveError()
    {
        var url = "https://example.com/" + new string('a', ScientificPublicationConstants.ExternalUrlMaxLength);

        _baseValidator.TestValidate(ValidDto() with { ExternalUrl = url }).ShouldHaveValidationErrorFor(x => x.ExternalUrl);
    }

    [Fact]
    public void Base_ValidPdfFile_ShouldNotHaveError()
    {
        _baseValidator.TestValidate(ValidDto() with { File = FormFile(10, "application/pdf") })
            .ShouldNotHaveValidationErrorFor(x => x.File);
    }

    [Theory]
    [InlineData(0, "application/pdf")]
    [InlineData(10, "image/png")]
    [InlineData(10, "text/html")]
    [InlineData(10, "")]
    public void Base_InvalidFile_ShouldHaveError(long length, string contentType)
    {
        _baseValidator.TestValidate(ValidDto() with { File = FormFile(length, contentType) })
            .ShouldHaveValidationErrorFor(x => x.File);
    }

    [Fact]
    public void Base_FileLargerThanLimit_ShouldHaveError_AndExactLimitIsAccepted()
    {
        _baseValidator.TestValidate(ValidDto() with { File = FormFile(PdfReportConstants.MaxPdfSizeInBytes, "application/pdf") })
            .ShouldNotHaveValidationErrorFor(x => x.File);
        _baseValidator.TestValidate(ValidDto() with { File = FormFile(PdfReportConstants.MaxPdfSizeInBytes + 1L, "application/pdf") })
            .ShouldHaveValidationErrorFor(x => x.File)
            .WithErrorMessage(string.Format(PdfReportConstants.FileTooLarge, PdfReportConstants.MaxPdfSizeInMb));
    }

    [Fact]
    public void Base_UnknownStatus_ShouldHaveError()
    {
        _baseValidator.TestValidate(ValidDto() with { Status = (Status)99 })
            .ShouldHaveValidationErrorFor(x => x.Status)
            .WithErrorMessage(ErrorMessagesConstants.UnknownStatusValue);
    }

    [Theory]
    [InlineData(false, null, false)]
    [InlineData(false, "   ", false)]
    [InlineData(true, null, true)]
    [InlineData(false, "https://example.com", true)]
    [InlineData(true, "https://example.com", true)]
    public void Create_RequiresAtLeastOneResource(bool hasFile, string? url, bool valid)
    {
        var validator = new CreateScientificPublicationValidator(_baseValidator);
        var dto = ValidDto() with { ExternalUrl = url, File = hasFile ? FormFile(10, "application/pdf") : null };

        var result = validator.TestValidate(new CreateScientificPublicationCommand(dto));

        if (valid)
        {
            result.ShouldNotHaveAnyValidationErrors();
        }
        else
        {
            Assert.Contains(result.Errors, error => error.ErrorMessage == ScientificPublicationConstants.ResourceRequired);
        }
    }

    [Fact]
    public void Update_ValidModel_ShouldNotHaveErrors()
    {
        var validator = new UpdateScientificPublicationValidator(_baseValidator);

        validator.TestValidate(new UpdateScientificPublicationCommand(ToUpdate(ValidDto()), 1)).ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Update_RemovePdfTogetherWithNewFile_ShouldHaveError()
    {
        var validator = new UpdateScientificPublicationValidator(_baseValidator);
        var dto = ToUpdate(ValidDto() with { File = FormFile(10, "application/pdf") }) with { RemovePdf = true };

        var result = validator.TestValidate(new UpdateScientificPublicationCommand(dto, 1));

        Assert.Contains(result.Errors, error => error.ErrorMessage == ScientificPublicationConstants.CannotRemovePdfAndUploadFile);
    }

    [Fact]
    public void Update_RemovePdfWithoutUrl_ShouldHaveResourceRequiredError()
    {
        var validator = new UpdateScientificPublicationValidator(_baseValidator);
        var dto = ToUpdate(ValidDto() with { ExternalUrl = null }) with { RemovePdf = true };

        var result = validator.TestValidate(new UpdateScientificPublicationCommand(dto, 1));

        Assert.Contains(result.Errors, error => error.ErrorMessage == ScientificPublicationConstants.ResourceRequired);
    }

    [Fact]
    public void Update_RemovePdfWithUrl_ShouldNotHaveErrors()
    {
        var validator = new UpdateScientificPublicationValidator(_baseValidator);
        var dto = ToUpdate(ValidDto()) with { RemovePdf = true };

        validator.TestValidate(new UpdateScientificPublicationCommand(dto, 1)).ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Update_NonPositiveId_ShouldHaveError()
    {
        var validator = new UpdateScientificPublicationValidator(_baseValidator);

        validator.TestValidate(new UpdateScientificPublicationCommand(ToUpdate(ValidDto()), 0))
            .ShouldHaveValidationErrorFor(x => x.Id);
    }

    [Fact]
    public void UpdateStatus_UnknownStatus_ShouldHaveError()
    {
        var validator = new UpdateScientificPublicationStatusValidator();

        validator.TestValidate(new UpdateScientificPublicationStatusCommand(
                1, new UpdateScientificPublicationStatusDto { Status = (Status)42 }))
            .ShouldHaveValidationErrorFor(x => x.Status.Status);
        validator.TestValidate(new UpdateScientificPublicationStatusCommand(
                1, new UpdateScientificPublicationStatusDto { Status = Status.Published }))
            .ShouldNotHaveAnyValidationErrors();
    }

    [Theory]
    [MemberData(nameof(InvalidReorderIds))]
    public void Reorder_InvalidIds_ShouldHaveError(List<long> ids)
    {
        var validator = new ReorderScientificPublicationsValidator();

        var result = validator.TestValidate(new ReorderScientificPublicationsCommand(
            new ReorderScientificPublicationsDto { OrderedIds = ids }));

        Assert.False(result.IsValid);
    }

    [Fact]
    public void Reorder_ValidIds_ShouldNotHaveErrors()
    {
        var validator = new ReorderScientificPublicationsValidator();

        validator.TestValidate(new ReorderScientificPublicationsCommand(
                new ReorderScientificPublicationsDto { OrderedIds = [3, 1, 2] }))
            .ShouldNotHaveAnyValidationErrors();
    }

    public static TheoryData<List<long>> InvalidReorderIds() => new()
    {
        new List<long>(),
        new List<long> { 1, 1 },
        new List<long> { 0, 1 },
        new List<long> { -1 },
        Enumerable.Range(1, ReorderConstants.MaxElementsSwapCount + 1).Select(i => (long)i).ToList()
    };

    private static CreateScientificPublicationDto ValidDto() => new()
    {
        Title = "Hippotherapy outcomes",
        Description = "A short description",
        ExternalUrl = "https://example.com/paper",
        Status = Status.Draft
    };

    private static UpdateScientificPublicationDto ToUpdate(CreateScientificPublicationDto dto) => new()
    {
        Title = dto.Title,
        Description = dto.Description,
        ExternalUrl = dto.ExternalUrl,
        Status = dto.Status,
        File = dto.File
    };

    private static IFormFile FormFile(long length, string contentType)
    {
        var file = new Mock<IFormFile>();
        file.SetupGet(f => f.Length).Returns(length);
        file.SetupGet(f => f.ContentType).Returns(contentType);
        file.SetupGet(f => f.FileName).Returns("paper.pdf");
        return file.Object;
    }
}

using FluentValidation.TestHelper;
using VictoryCenter.BLL.Constants;
using VictoryCenter.BLL.DTOs.Admin.MediaCoverageItems;
using VictoryCenter.BLL.Validators.MediaCoverageItems;
using VictoryCenter.DAL.Enums;

namespace VictoryCenter.UnitTests.ValidatorsTests.MediaCoverageItems;

public class BaseMediaCoverageItemValidatorTests
{
    private readonly BaseMediaCoverageItemValidator _validator = new();

    [Fact]
    public void Validate_ValidModel_ShouldNotHaveErrors()
    {
        var result = _validator.TestValidate(CreateValidDto());

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void Validate_ImageIdNotPositive_ShouldHaveError(long imageId)
    {
        var result = _validator.TestValidate(CreateValidDto() with { ImageId = imageId });

        result.ShouldHaveValidationErrorFor(x => x.ImageId)
            .WithErrorMessage(ErrorMessagesConstants.PropertyMustBePositive(nameof(CreateMediaCoverageItemDto.ImageId)));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Validate_ExternalUrlMissing_ShouldHaveRequiredError(string? url)
    {
        var result = _validator.TestValidate(CreateValidDto() with { ExternalUrl = url! });

        result.ShouldHaveValidationErrorFor(x => x.ExternalUrl)
            .WithErrorMessage(ErrorMessagesConstants.PropertyIsRequired(nameof(CreateMediaCoverageItemDto.ExternalUrl)));
    }

    [Theory]
    [InlineData("javascript:alert(1)")]
    [InlineData("data:text/html;base64,PHNjcmlwdD4=")]
    [InlineData("ftp://example.com/file")]
    [InlineData("file:///etc/passwd")]
    [InlineData("/relative/path")]
    [InlineData("example.com/article")]
    [InlineData("https://user:password@example.com/article")]
    public void Validate_UnsafeExternalUrl_ShouldHaveError(string url)
    {
        var result = _validator.TestValidate(CreateValidDto() with { ExternalUrl = url });

        result.ShouldHaveValidationErrorFor(x => x.ExternalUrl)
            .WithErrorMessage(MediaCoverageItemConstants.ExternalUrlMustBeHttpOrHttps);
    }

    [Theory]
    [InlineData("http://example.com")]
    [InlineData("https://news.example.com/2026/article?id=5#top")]
    [InlineData("  https://example.com/padded  ")]
    public void Validate_HttpOrHttpsUrl_ShouldNotHaveError(string url)
    {
        var result = _validator.TestValidate(CreateValidDto() with { ExternalUrl = url });

        result.ShouldNotHaveValidationErrorFor(x => x.ExternalUrl);
    }

    [Fact]
    public void Validate_ExternalUrlTooLong_ShouldHaveError()
    {
        var url = "https://example.com/" + new string('a', MediaCoverageItemConstants.ExternalUrlMaxLength);

        var result = _validator.TestValidate(CreateValidDto() with { ExternalUrl = url });

        result.ShouldHaveValidationErrorFor(x => x.ExternalUrl)
            .WithErrorMessage(ErrorMessagesConstants.PropertyMustHaveAMaximumLengthOfNCharacters(
                nameof(CreateMediaCoverageItemDto.ExternalUrl),
                MediaCoverageItemConstants.ExternalUrlMaxLength));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Validate_AltTextMissing_ShouldHaveRequiredError(string? altText)
    {
        var result = _validator.TestValidate(CreateValidDto() with { AltText = altText! });

        result.ShouldHaveValidationErrorFor(x => x.AltText)
            .WithErrorMessage(ErrorMessagesConstants.PropertyIsRequired(nameof(CreateMediaCoverageItemDto.AltText)));
    }

    [Fact]
    public void Validate_AltTextTooLong_ShouldHaveError()
    {
        var altText = new string('a', MediaCoverageItemConstants.AltTextMaxLength + 1);

        var result = _validator.TestValidate(CreateValidDto() with { AltText = altText });

        result.ShouldHaveValidationErrorFor(x => x.AltText)
            .WithErrorMessage(ErrorMessagesConstants.PropertyMustHaveAMaximumLengthOfNCharacters(
                nameof(CreateMediaCoverageItemDto.AltText),
                MediaCoverageItemConstants.AltTextMaxLength));
    }

    [Fact]
    public void Validate_UnknownStatus_ShouldHaveError()
    {
        var result = _validator.TestValidate(CreateValidDto() with { Status = (Status)99 });

        result.ShouldHaveValidationErrorFor(x => x.Status)
            .WithErrorMessage(ErrorMessagesConstants.UnknownStatusValue);
    }

    private static CreateMediaCoverageItemDto CreateValidDto() => new()
    {
        ImageId = 1,
        ExternalUrl = "https://example.com/article",
        AltText = "Logo of the news outlet",
        Status = Status.Draft
    };
}

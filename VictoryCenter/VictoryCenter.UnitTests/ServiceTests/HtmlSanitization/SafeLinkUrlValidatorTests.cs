using VictoryCenter.BLL.Services.HtmlSanitization;

namespace VictoryCenter.UnitTests.ServiceTests.HtmlSanitization;

public class SafeLinkUrlValidatorTests
{
    private readonly SafeLinkUrlValidator _validator = new();

    [Theory]
    [InlineData("https://example.com")]
    [InlineData("http://example.com")]
    [InlineData("HTTPS://EXAMPLE.COM")]
    [InlineData("https://sub.example.com.ua/path?q=1&b=2#top")]
    [InlineData("https://example.com:8080/path")]
    [InlineData("https://user@example.com")]
    [InlineData("http://192.168.0.1")]
    [InlineData("https://приклад.укр")]
    [InlineData("https://xn--80aikifvh.xn--j1amh")]
    [InlineData("mailto:info@example.com")]
    [InlineData("tel:+380671234567")]
    public void IsSafe_AllowedUrl_ShouldReturnTrue(string url)
    {
        // Act
        var result = _validator.IsSafe(url);

        // Assert
        Assert.True(result);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("javascript:alert(1)")]
    [InlineData("JaVaScRiPt:alert(1)")]
    [InlineData("data:text/html,<script>alert(1)</script>")]
    [InlineData("vbscript:msgbox(1)")]
    [InlineData("ftp://example.com")]
    [InlineData("file:///etc/passwd")]
    [InlineData("/relative/path")]
    [InlineData("./relative")]
    [InlineData("#anchor")]
    [InlineData("?query")]
    [InlineData("//evil.com")]
    [InlineData("example.com")]
    [InlineData("https:\\evil.com")]
    [InlineData("https://evil.com\\@good.com")]
    [InlineData("https:example.com")]
    [InlineData("https://")]
    [InlineData("https://localhost")]
    [InlineData("https://1234")]
    [InlineData("https://1.5")]
    [InlineData("https://example.c0m")]
    [InlineData("https://example.com.")]
    [InlineData("https://.example.com")]
    [InlineData("https://[::1]")]
    [InlineData("https://exa mple.com")]
    [InlineData(" https://example.com")]
    [InlineData("https://example.com\n")]
    [InlineData("https://exa\u0000mple.com")]
    [InlineData("mailto:")]
    [InlineData("tel:")]
    [InlineData("https://a\uFF0Fb.com")]
    public void IsSafe_DisallowedUrl_ShouldReturnFalse(string? url)
    {
        // Act
        var result = _validator.IsSafe(url);

        // Assert
        Assert.False(result);
    }
}

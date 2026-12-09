using VictoryCenter.BLL.Services.HtmlSanitization;

namespace VictoryCenter.UnitTests.ServiceTests.HtmlSanitization;

public class RichTextSanitizerTests
{
    private readonly RichTextSanitizer _sanitizer = new(new SafeLinkUrlValidator());

    [Theory]
    [InlineData("<p>Plain paragraph</p>")]
    [InlineData("<p>Hello <strong>bold</strong> and <em>italic</em><br>next line</p>")]
    [InlineData("<p><b>bold</b> and <i>italic</i></p><p>Second paragraph</p>")]
    [InlineData("<p>Привіт, <strong>світ</strong></p>")]
    [InlineData("<p>a&nbsp;&nbsp;b</p>")]
    [InlineData("<p>Tom &amp; Jerry &lt;3 \"quoted\" 'single'</p>")]
    [InlineData("<p>&lt;script&gt;alert(1)&lt;/script&gt;</p>")]
    [InlineData("Plain text without markup")]
    public void Sanitize_SupportedFormatting_ShouldRemainUnchanged(string input)
    {
        // Act
        var result = _sanitizer.Sanitize(input);

        // Assert
        Assert.Equal(input, result.Html);
        Assert.False(result.HasRemovedContent);
    }

    [Theory]
    [InlineData("<p>Text<script>alert(1)</script>after</p>", "<p>Textafter</p>")]
    [InlineData("<p>x<img src=x onerror=alert(1)>y</p>", "<p>xy</p>")]
    [InlineData("<p onclick=\"alert(1)\">x</p>", "<p>x</p>")]
    [InlineData("<p style=\"color:red\" class=\"c\">x</p>", "<p>x</p>")]
    [InlineData("<a href=\"javascript:alert(1)\">click</a>", "click")]
    [InlineData("<a href=\"/relative\">link</a>", "link")]
    [InlineData("<p>x<iframe src=\"https://evil.example\">inner</iframe>y</p>", "<p>xy</p>")]
    [InlineData("<svg onload=alert(1)><circle/></svg>ok", "ok")]
    [InlineData("<style>p{color:red}</style><p>x</p>", "<p>x</p>")]
    [InlineData("<!-- comment --><p>x</p>", "<p>x</p>")]
    [InlineData("<math><mtext><table><mglyph><style><img src=x onerror=alert(1)>", "")]
    public void Sanitize_UnsafeMarkup_ShouldBeRemoved(string input, string expected)
    {
        // Act
        var result = _sanitizer.Sanitize(input);

        // Assert
        Assert.Equal(expected, result.Html);
        Assert.True(result.HasRemovedContent);
    }

    [Theory]
    [InlineData("<p><span style=\"color:red\">red</span> text</p>", "<p>red text</p>")]
    [InlineData("<div><p>nested</p></div>", "<p>nested</p>")]
    [InlineData("<h1>Heading</h1>", "Heading")]
    public void Sanitize_UnsupportedWrapperTags_ShouldBeUnwrappedKeepingText(string input, string expected)
    {
        // Act
        var result = _sanitizer.Sanitize(input);

        // Assert
        Assert.Equal(expected, result.Html);
        Assert.True(result.HasRemovedContent);
    }

    [Theory]
    [InlineData("<p>a<br/>b</p>", "<p>a<br>b</p>")]
    [InlineData("<p>a&#160;b</p>", "<p>a&nbsp;b</p>")]
    [InlineData("<p>a b</p>", "<p>a&nbsp;b</p>")]
    [InlineData("<P>Upper case</P>", "<p>Upper case</p>")]
    public void Sanitize_EquivalentSerialization_ShouldNormalizeWithoutReportingRemovals(string input, string expected)
    {
        // Act
        var result = _sanitizer.Sanitize(input);

        // Assert
        Assert.Equal(expected, result.Html);
        Assert.False(result.HasRemovedContent);
    }

    [Theory]
    [InlineData("<p>Hello <strong>bold</strong><br>a&nbsp;&nbsp;b &amp; c</p>")]
    [InlineData("<p>Text<script>alert(1)</script><img src=x onerror=alert(1)><span>kept</span></p>")]
    [InlineData("<math><mtext><table><mglyph><style><img src=x onerror=alert(1)>")]
    [InlineData("<p>a&#160;b<br/></p>")]
    public void Sanitize_AlreadySanitizedOutput_ShouldNotChangeOnSecondPass(string input)
    {
        // Arrange
        var once = _sanitizer.Sanitize(input).Html;

        // Act
        var twice = _sanitizer.Sanitize(once);

        // Assert
        Assert.Equal(once, twice.Html);
        Assert.False(twice.HasRemovedContent);
    }

    [Fact]
    public void Sanitize_UnsafeMarkup_ShouldReportRemovedItems()
    {
        // Act
        var result = _sanitizer.Sanitize("<p onclick=\"x()\">a<script>b</script><!-- c --></p>");

        // Assert
        Assert.Contains("<script>", result.RemovedItems);
        Assert.Contains("onclick attribute", result.RemovedItems);
        Assert.Contains("comment", result.RemovedItems);
    }

    [Fact]
    public void Sanitize_TagRemovedWithContent_ShouldNotReportItsDescendants()
    {
        // Act
        var result = _sanitizer.Sanitize("<p>a<svg><circle onload=\"x()\"/><path/></svg></p>");

        // Assert
        Assert.Equal("<p>a</p>", result.Html);
        Assert.Equal(["<svg>"], result.RemovedItems);
    }

    [Theory]
    [InlineData("<p>Visit <a href=\"https://example.com\" target=\"_blank\" rel=\"noopener noreferrer\">example</a> today</p>")]
    [InlineData("<p><a href=\"http://192.168.0.1/path?q=1&amp;b=2#top\" target=\"_blank\" rel=\"noopener noreferrer\">router</a></p>")]
    [InlineData("<p><a href=\"mailto:info@example.com\" target=\"_blank\" rel=\"noopener noreferrer\">mail</a></p>")]
    [InlineData("<p><a href=\"tel:+380671234567\" target=\"_blank\" rel=\"noopener noreferrer\">call</a></p>")]
    [InlineData("<p><strong><a href=\"https://example.com\" target=\"_blank\" rel=\"noopener noreferrer\">bold link</a></strong></p>")]
    [InlineData("<p><a href=\"https://example.com\" target=\"_blank\" rel=\"noopener noreferrer\"><em>italic</em> link</a></p>")]
    [InlineData("<p><a href=\"https://приклад.укр\" target=\"_blank\" rel=\"noopener noreferrer\">IDN</a></p>")]
    public void Sanitize_SafeLinkFromEditor_ShouldRemainUnchanged(string input)
    {
        // Act
        var result = _sanitizer.Sanitize(input);

        // Assert
        Assert.Equal(input, result.Html);
        Assert.False(result.HasRemovedContent);
    }

    [Theory]
    [InlineData("<a href=\"https://example.com\">link</a>")]
    [InlineData("<a href=\"https://example.com\" target=\"_self\">link</a>")]
    [InlineData("<a rel=\"opener\" target=\"_top\" href=\"https://example.com\">link</a>")]
    public void Sanitize_SafeLink_ShouldForceTargetAndRel(string input)
    {
        // Act
        var result = _sanitizer.Sanitize(input);

        // Assert
        Assert.Equal("<a href=\"https://example.com\" target=\"_blank\" rel=\"noopener noreferrer\">link</a>", result.Html);
        Assert.False(result.HasRemovedContent);
    }

    [Theory]
    [InlineData("<p><a href=\"javascript:alert(1)\">click</a></p>")]
    [InlineData("<p><a href=\"JaVaScRiPt:alert(1)\">click</a></p>")]
    [InlineData("<p><a href=\"jav&#x09;ascript:alert(1)\">click</a></p>")]
    [InlineData("<p><a href=\"data:text/html;base64,PHNjcmlwdD5hbGVydCgxKTwvc2NyaXB0Pg==\">click</a></p>")]
    [InlineData("<p><a href=\"vbscript:msgbox(1)\">click</a></p>")]
    [InlineData("<p><a href=\"ftp://example.com\">click</a></p>")]
    [InlineData("<p><a href=\"/relative/path\">click</a></p>")]
    [InlineData("<p><a href=\"#anchor\">click</a></p>")]
    [InlineData("<p><a href=\"//evil.com\">click</a></p>")]
    [InlineData("<p><a href=\"https:\\evil.com\">click</a></p>")]
    [InlineData("<p><a href=\"https://evil.com\\@good.com\">click</a></p>")]
    [InlineData("<p><a href=\"https://localhost\">click</a></p>")]
    [InlineData("<p><a href=\"https://1234\">click</a></p>")]
    [InlineData("<p><a href=\"https://example.c0m\">click</a></p>")]
    [InlineData("<p><a href=\"https://exa mple.com\">click</a></p>")]
    [InlineData("<p><a href=\"mailto:\">click</a></p>")]
    [InlineData("<p><a href=\"\">click</a></p>")]
    [InlineData("<p><a>click</a></p>")]
    [InlineData("<p><a href=\"https://a\uFF0Fb.com\">click</a></p>")]
    public void Sanitize_UnsafeLink_ShouldBeUnwrappedKeepingText(string input)
    {
        // Act
        var result = _sanitizer.Sanitize(input);

        // Assert
        Assert.Equal("<p>click</p>", result.Html);
        Assert.True(result.HasRemovedContent);
    }

    [Theory]
    [InlineData("<a href=\"https://example.com\" onclick=\"alert(1)\">link</a>", "onclick attribute")]
    [InlineData("<a href=\"https://example.com\" style=\"color:red\">link</a>", "style attribute")]
    [InlineData("<a href=\"https://example.com\" class=\"c\">link</a>", "class attribute")]
    [InlineData("<a href=\"https://example.com\" title=\"t\">link</a>", "title attribute")]
    [InlineData("<a href=\"https://example.com\" data-x=\"1\">link</a>", "data-x attribute")]
    public void Sanitize_LinkWithExtraAttributes_ShouldKeepOnlyHrefTargetAndRel(string input, string removedItem)
    {
        // Act
        var result = _sanitizer.Sanitize(input);

        // Assert
        Assert.Equal("<a href=\"https://example.com\" target=\"_blank\" rel=\"noopener noreferrer\">link</a>", result.Html);
        Assert.Contains(removedItem, result.RemovedItems);
    }

    [Theory]
    [InlineData("<p href=\"https://example.com\">x</p>", "href attribute")]
    [InlineData("<strong target=\"_blank\">x</strong>", "target attribute")]
    [InlineData("<em rel=\"noopener\">x</em>", "rel attribute")]
    public void Sanitize_LinkAttributesOnOtherTags_ShouldBeRemoved(string input, string removedItem)
    {
        // Act
        var result = _sanitizer.Sanitize(input);

        // Assert
        Assert.DoesNotContain(removedItem.Split(' ')[0] + "=", result.Html);
        Assert.Contains(removedItem, result.RemovedItems);
    }

    [Theory]
    [InlineData("<p>a<a href=\"https://example.com\"></a>b</p>", "<p>ab</p>")]
    [InlineData("<p>a<a href=\"https://example.com\">   </a>b</p>", "<p>a   b</p>")]
    [InlineData("<p>a<a href=\"https://example.com\"><br></a>b</p>", "<p>a<br>b</p>")]
    public void Sanitize_LinkWithoutVisibleText_ShouldBeUnwrapped(string input, string expected)
    {
        // Act
        var result = _sanitizer.Sanitize(input);

        // Assert
        Assert.Equal(expected, result.Html);
        Assert.Contains("<a> without text", result.RemovedItems);
    }

    [Fact]
    public void Sanitize_NestedLinks_ShouldNotProduceNestedAnchors()
    {
        // Act
        var result = _sanitizer.Sanitize(
            "<p><a href=\"https://one.com\">one <a href=\"javascript:alert(1)\">two</a> three</a></p>");

        // Assert
        Assert.Equal(
            "<p><a href=\"https://one.com\" target=\"_blank\" rel=\"noopener noreferrer\">one </a>two three</p>",
            result.Html);
    }

    [Fact]
    public void Sanitize_UnsafeHref_ShouldReportSchemeOnly()
    {
        // Act
        var result = _sanitizer.Sanitize("<p><a href=\"javascript:alert(document.cookie)\">x</a></p>");

        // Assert
        Assert.Equal(["unsafe href (javascript)"], result.RemovedItems);
    }

    [Fact]
    public void Sanitize_RelativeHref_ShouldReportMissingScheme()
    {
        // Act
        var result = _sanitizer.Sanitize("<p><a href=\"/admin\">x</a></p>");

        // Assert
        Assert.Equal(["unsafe href (no scheme)"], result.RemovedItems);
    }

    [Theory]
    [InlineData("<p><a href=\"https://example.com\" onclick=\"x()\" target=\"_self\">link</a></p>")]
    [InlineData("<p><a href=\"javascript:alert(1)\">link</a><a href=\"https://example.com\"></a></p>")]
    public void Sanitize_SanitizedLinks_ShouldNotChangeOnSecondPass(string input)
    {
        // Arrange
        var once = _sanitizer.Sanitize(input).Html;

        // Act
        var twice = _sanitizer.Sanitize(once);

        // Assert
        Assert.Equal(once, twice.Html);
        Assert.False(twice.HasRemovedContent);
    }
}

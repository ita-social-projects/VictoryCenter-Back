using System.Text.RegularExpressions;
using VictoryCenter.BLL.Constants;
using VictoryCenter.BLL.Interfaces.HtmlSanitization;

namespace VictoryCenter.BLL.Services.HtmlSanitization;

/// <summary>
/// Accepts only absolute http(s) URLs whose host is a domain with a letter top-level domain or a
/// dotted-quad IPv4 address, and non-empty mailto:/tel: links. Mirrors isSafeLinkUrl in the frontend.
/// </summary>
public sealed class SafeLinkUrlValidator : ISafeLinkUrlValidator
{
    private const RegexOptions PatternOptions = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled;

    private static readonly TimeSpan RegexTimeout = TimeSpan.FromMilliseconds(100);

    // Dots are left out of the scheme so that "example.com:8080" is read as a host, not a scheme
    private static readonly Regex SchemeRegex = new(@"^([a-z][a-z0-9+-]*):", PatternOptions, RegexTimeout);

    // The authority as written: everything after "//" up to the first "/", "?" or "#"
    private static readonly Regex WrittenAuthorityRegex = new(@"^https?://([^/?#]*)", PatternOptions, RegexTimeout);

    private static readonly Regex DottedQuadRegex = new(@"^(?:[0-9]{1,3}\.){3}[0-9]{1,3}$", PatternOptions, RegexTimeout);

    // Two or more letters of any script, or a punycode ("xn--") label
    private static readonly Regex TopLevelDomainRegex = new(@"^(?:\p{L}{2,}|xn--[a-z0-9-]+)$", PatternOptions, RegexTimeout);

    public bool IsSafe(string? url)
    {
        try
        {
            return IsSafeCore(url);
        }
        catch (Exception ex) when (ex is UriFormatException or RegexMatchTimeoutException)
        {
            return false;
        }
    }

    private static bool IsSafeCore(string? url)
    {
        // A URL parser reads "\" as "/", so the host it sees can differ from the written one
        if (string.IsNullOrEmpty(url) || url.Any(IsWhiteSpaceOrControl) || url.Contains('\\'))
        {
            return false;
        }

        var schemeMatch = SchemeRegex.Match(url);
        if (!schemeMatch.Success)
        {
            return false;
        }

        var scheme = schemeMatch.Groups[1].Value;
        if (!RichTextLinkConstants.AllowedSchemes.Contains(scheme))
        {
            return false;
        }

        return RichTextLinkConstants.HttpSchemes.Contains(scheme)
            ? IsSafeHttpUrl(url)
            : url.Length > schemeMatch.Length;
    }

    private static bool IsSafeHttpUrl(string url)
    {
        var authorityMatch = WrittenAuthorityRegex.Match(url);
        if (!authorityMatch.Success)
        {
            return false;
        }

        // The parser turns hosts such as "1234" or "1.5" into IPv4 addresses, so the written host is checked too
        var authority = authorityMatch.Groups[1].Value;
        var writtenHost = authority[(authority.LastIndexOf('@') + 1)..].Split(':')[0];

        return IsValidHostname(writtenHost)
            && Uri.TryCreate(url, UriKind.Absolute, out var uri)
            && IsValidHostname(uri.IdnHost);
    }

    private static bool IsValidHostname(string host)
    {
        if (DottedQuadRegex.IsMatch(host))
        {
            return true;
        }

        var labels = host.Split('.');
        return labels.Length > 1
            && labels.All(label => label.Length > 0)
            && TopLevelDomainRegex.IsMatch(labels[^1]);
    }

    private static bool IsWhiteSpaceOrControl(char c)
    {
        return char.IsWhiteSpace(c) || char.IsControl(c) || c == '\uFEFF';
    }
}

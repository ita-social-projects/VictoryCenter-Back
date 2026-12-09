using System.Text.RegularExpressions;
using AngleSharp.Css.Dom;
using AngleSharp.Dom;
using AngleSharp.Html.Dom;
using Ganss.Xss;
using VictoryCenter.BLL.Constants;
using VictoryCenter.BLL.Interfaces.HtmlSanitization;

namespace VictoryCenter.BLL.Services.HtmlSanitization;

public class RichTextSanitizer : IRichTextSanitizer
{
    // Other disallowed tags are unwrapped and keep their text; these are dropped together with their content
    internal static readonly IReadOnlySet<string> TagsRemovedWithContent = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "script", "style", "iframe", "frame", "frameset", "object", "embed", "applet", "noscript", "noembed",
        "noframes", "template", "textarea", "select", "svg", "math", "title", "head", "xmp", "plaintext",
    };

    // Only for log messages: the scheme of a rejected href is logged, never the full URL
    private static readonly Regex LoggedSchemeRegex = new(
        @"^\s*([a-z][a-z0-9+.-]{0,31}):",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled,
        TimeSpan.FromMilliseconds(100));

    // Matches the output of the admin rich-text editor: paragraphs, bold, italic, line breaks and links.
    // Ganss allows these attributes on every allowed tag, so EnforceSafeLinks keeps them only on <a>.
    private static readonly HtmlSanitizerOptions Options = new()
    {
        AllowedTags = new HashSet<string>(["p", "strong", "em", "b", "i", "br", RichTextLinkConstants.TagName], StringComparer.OrdinalIgnoreCase),
        AllowedAttributes = new HashSet<string>(RichTextLinkConstants.Attributes, StringComparer.OrdinalIgnoreCase),
        AllowedCssClasses = new HashSet<string>(),
        AllowedCssProperties = new HashSet<string>(),
        AllowedAtRules = new HashSet<CssRuleType>(),
        AllowedSchemes = new HashSet<string>(RichTextLinkConstants.AllowedSchemes, StringComparer.OrdinalIgnoreCase),
        UriAttributes = new HashSet<string>([RichTextLinkConstants.HrefAttribute], StringComparer.OrdinalIgnoreCase),
        UriListAttributes = new HashSet<string>(),
    };

    private readonly ISafeLinkUrlValidator _linkUrlValidator;

    public RichTextSanitizer(ISafeLinkUrlValidator linkUrlValidator)
    {
        _linkUrlValidator = linkUrlValidator;
    }

    public RichTextSanitizationResult Sanitize(string html)
    {
        var removedItems = new List<string>();

        // Links whose href Ganss already removed (and reported) as unsafe
        var linksWithRemovedHref = new HashSet<IElement>();

        // A new instance per call because the event handlers collect per-call state
        var sanitizer = new HtmlSanitizer(Options) { KeepChildNodes = true };

        sanitizer.RemovingTag += (_, e) =>
        {
            // Already removed together with a dropped ancestor
            if (e.Tag.Owner?.Contains(e.Tag) != true)
            {
                e.Cancel = true;
                return;
            }

            removedItems.Add($"<{e.Tag.LocalName}>");

            if (TagsRemovedWithContent.Contains(e.Tag.LocalName))
            {
                e.Cancel = true;
                e.Tag.Remove();
            }
        };
        sanitizer.RemovingAttribute += (_, e) =>
        {
            if (e.Reason != RemoveReason.NotAllowedUrlValue)
            {
                removedItems.Add($"{e.Attribute.Name} attribute");
                return;
            }

            removedItems.Add(DescribeUnsafeHref(e.Attribute.Value));
            if (IsLink(e.Tag))
            {
                linksWithRemovedHref.Add(e.Tag);
            }
        };
        sanitizer.RemovingComment += (_, _) => removedItems.Add("comment");
        sanitizer.PostProcessDom += (_, e) => EnforceSafeLinks(e.Document, removedItems, linksWithRemovedHref);

        var sanitizedHtml = sanitizer.Sanitize(html);

        return new RichTextSanitizationResult(sanitizedHtml, removedItems.Distinct().ToList());
    }

    private static bool IsLink(IElement element)
    {
        return string.Equals(element.LocalName, RichTextLinkConstants.TagName, StringComparison.OrdinalIgnoreCase);
    }

    private static void Unwrap(IElement element)
    {
        if (element.HasChildNodes)
        {
            element.Replace([.. element.ChildNodes]);
        }
        else
        {
            element.Remove();
        }
    }

    private static string DescribeUnsafeHref(string? href)
    {
        var schemeMatch = LoggedSchemeRegex.Match(href ?? string.Empty);
        var scheme = schemeMatch.Success ? schemeMatch.Groups[1].Value.ToLowerInvariant() : "no scheme";
        return $"unsafe href ({scheme})";
    }

    private static void RemoveLinkAttributesFromOtherTags(IElement body, List<string> removedItems)
    {
        foreach (var element in body.QuerySelectorAll("*").Where(element => !IsLink(element)))
        {
            foreach (var attributeName in RichTextLinkConstants.Attributes.Where(element.HasAttribute))
            {
                element.RemoveAttribute(attributeName);
                removedItems.Add($"{attributeName} attribute");
            }
        }
    }

    private static void SetLinkAttributes(IElement link, string href)
    {
        // Rebuilt in a fixed order, so the output is stable and equal to what the editor sends
        foreach (var attributeName in link.Attributes.Select(attribute => attribute.Name).ToList())
        {
            link.RemoveAttribute(attributeName);
        }

        link.SetAttribute(RichTextLinkConstants.HrefAttribute, href);
        link.SetAttribute(RichTextLinkConstants.TargetAttribute, RichTextLinkConstants.Target);
        link.SetAttribute(RichTextLinkConstants.RelAttribute, RichTextLinkConstants.Rel);
    }

    // Unwraps links with an unsafe or missing href, or without visible text, keeping their content.
    // Forces target and rel on the remaining links and removes every other attribute.
    private void EnforceSafeLinks(IHtmlDocument document, List<string> removedItems, HashSet<IElement> linksWithRemovedHref)
    {
        if (document.Body is not { } body)
        {
            return;
        }

        RemoveLinkAttributesFromOtherTags(body, removedItems);

        foreach (var link in body.QuerySelectorAll(RichTextLinkConstants.TagName).ToList())
        {
            var href = link.GetAttribute(RichTextLinkConstants.HrefAttribute);

            if (!_linkUrlValidator.IsSafe(href))
            {
                if (!linksWithRemovedHref.Contains(link))
                {
                    removedItems.Add(string.IsNullOrEmpty(href) ? "<a> without href" : DescribeUnsafeHref(href));
                }

                Unwrap(link);
                continue;
            }

            if (string.IsNullOrWhiteSpace(link.TextContent))
            {
                removedItems.Add("<a> without text");
                Unwrap(link);
                continue;
            }

            SetLinkAttributes(link, href!);
        }
    }
}

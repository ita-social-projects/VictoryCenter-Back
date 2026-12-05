namespace VictoryCenter.BLL.Constants;

/// <summary>
/// Rules for links in rich-text HTML. They match the admin rich-text editor (link-url.ts on the frontend).
/// </summary>
public static class RichTextLinkConstants
{
    public const string TagName = "a";
    public const string HrefAttribute = "href";
    public const string TargetAttribute = "target";
    public const string RelAttribute = "rel";

    public const string Target = "_blank";
    public const string Rel = "noopener noreferrer";

    public static readonly IReadOnlyList<string> Attributes = [HrefAttribute, TargetAttribute, RelAttribute];

    public static readonly IReadOnlySet<string> HttpSchemes = new HashSet<string>(["http", "https"], StringComparer.OrdinalIgnoreCase);

    public static readonly IReadOnlySet<string> AllowedSchemes = new HashSet<string>(["http", "https", "mailto", "tel"], StringComparer.OrdinalIgnoreCase);
}

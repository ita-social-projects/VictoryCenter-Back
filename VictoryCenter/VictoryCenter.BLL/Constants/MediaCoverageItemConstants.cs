namespace VictoryCenter.BLL.Constants;

public static class MediaCoverageItemConstants
{
    public static readonly int ExternalUrlMaxLength = 2048;
    public static readonly int AltTextMinLength = 1;
    public static readonly int AltTextMaxLength = 200;

    public static readonly string ExternalUrlMustBeHttpOrHttps =
        "ExternalUrl must be an absolute http or https URL without embedded credentials";

    public static readonly string LocalizationAlreadyExists =
        "A translation for this media coverage item and language already exists";

    public static readonly string LocalizationForPrimaryLanguageNotAllowed =
        "Translations cannot be created for the primary language; its alt text is stored on the media coverage item";

    // Rejects javascript:, data:, relative and credential-bearing URLs.
    public static bool IsSafeExternalUrl(string? url)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return false;
        }

        return Uri.TryCreate(url.Trim(), UriKind.Absolute, out var uri)
            && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)
            && !string.IsNullOrEmpty(uri.Host)
            && string.IsNullOrEmpty(uri.UserInfo);
    }
}

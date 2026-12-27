namespace VictoryCenter.BLL.Constants;

public static class BlockTitleConstants
{
    public static readonly int TitleMaxLength = 100;

    public static readonly string PublicationsReviewsKey = "publications-reviews";
    public static readonly string PublicationsVideoReviewsKey = "publications-video-reviews";

    public static readonly IReadOnlyList<string> SupportedKeys =
    [
        PublicationsReviewsKey,
        PublicationsVideoReviewsKey,
    ];

    public static readonly string TitleMustBeSingleLine =
        "Title must not contain line breaks or control characters";

    public static readonly string LocalizationForPrimaryLanguageNotAllowed =
        "Localizations cannot contain the primary language; its title is stored on the block title";

    public static readonly string ConcurrencyConflict =
        "Block title was modified by another user. Please refresh and try again.";
}

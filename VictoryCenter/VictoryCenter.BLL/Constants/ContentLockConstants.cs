namespace VictoryCenter.BLL.Constants;

public static class ContentLockConstants
{
    #pragma warning disable S2339
    public const string EventNewsResourceType = "EventNews";
    public const string CompanyProfileResourceType = "CompanyProfile";
    public const string CorrespondentBankDetailsResourceType = "CorrespondentBankDetails";
    public const string ForeignBankDetailsResourceType = "ForeignBankDetails";
    public const string UahBankDetailsResourceType = "UahBankDetails";
    public const string SupportOptionsResourceType = "SupportOptions";
    public const string EventNewsCategoryResourceType = "EventNewsCategory";
    public const string EventsPageResourceType = "EventsPage";
    public const string FeedbackReviewResourceType = "FeedbackReview";
    public const string FeedbackHistoryResourceType = "FeedbackHistory";
    public const string FaqQuestionResourceType = "FaqQuestion";
    public const string HippotherapyLandingPageResourceType = "HippotherapyLandingPage";
    public const string HippotherapyProgramCategoryResourceType = "HippotherapyProgramCategory";
    public const string HippotherapyProgramResourceType = "HippotherapyProgram";
    public const string HistoryResourceType = "History";
    public const string ImageResourceType = "Image";
    public const string MainPageResourceType = "MainPage";
    public const string PartnerSectionResourceType = "PartnerSection";
    public const string ReportDataResourceType = "ReportData";
    public const string TeamCategoryResourceType = "TeamCategory";
    public const string TeamMemberResourceType = "TeamMember";
    public const string VideoReviewResourceType = "VideoReview";
    public const string WhoWeAreContentResourceType = "WhoWeAreContent";
    public const string LocalizationLanguageResourceType = "LocalizationLanguage";
    public const string BlockTitleResourceType = "BlockTitle";
    #pragma warning restore S2339
    public static readonly string LockIdHeader = "X-Content-Lock-Id";
    public static readonly string ConnectionIdHeader = "X-Content-Connection-Id";
    public static readonly string SessionItemKey = "ContentLockSession";
    public static readonly string ValidLockRequiredMessage = "A valid content lock is required for this update.";
    public static readonly string AuthenticatedAdministratorIdentityRequiredMessage = "Authenticated administrator identity is required.";
    public static readonly string UnsupportedResourceMessage = "The requested content lock resource is not supported.";
}

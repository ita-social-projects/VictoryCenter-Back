using VictoryCenter.BLL.Constants;
using VictoryCenter.BLL.DTOs.Concurrency.WebSocket;
using VictoryCenter.BLL.Interfaces.Concurrency;

namespace VictoryCenter.WebAPI.Services.Concurrency;

public sealed class ContentLockResourcePolicy : IContentLockResourcePolicy
{
    private static readonly HashSet<string> SupportedResourceTypes =
    [
        ContentLockConstants.EventNewsResourceType,
        ContentLockConstants.CompanyProfileResourceType,
        ContentLockConstants.CorrespondentBankDetailsResourceType,
        ContentLockConstants.ForeignBankDetailsResourceType,
        ContentLockConstants.UahBankDetailsResourceType,
        ContentLockConstants.SupportOptionsResourceType,
        ContentLockConstants.EventNewsCategoryResourceType,
        ContentLockConstants.EventsPageResourceType,
        ContentLockConstants.FeedbackReviewResourceType,
        ContentLockConstants.FeedbackHistoryResourceType,
        ContentLockConstants.FaqQuestionResourceType,
        ContentLockConstants.HippotherapyLandingPageResourceType,
        ContentLockConstants.HippotherapyProgramCategoryResourceType,
        ContentLockConstants.HippotherapyProgramResourceType,
        ContentLockConstants.HistoryResourceType,
        ContentLockConstants.ImageResourceType,
        ContentLockConstants.MainPageResourceType,
        ContentLockConstants.PartnerSectionResourceType,
        ContentLockConstants.ReportDataResourceType,
        ContentLockConstants.TeamCategoryResourceType,
        ContentLockConstants.TeamMemberResourceType,
        ContentLockConstants.VideoReviewResourceType,
        ContentLockConstants.WhoWeAreContentResourceType,
        ContentLockConstants.LocalizationLanguageResourceType,
        ContentLockConstants.BlockTitleResourceType,
    ];

    public bool IsSupported(ContentLockResourceDto resource)
        => resource.ResourceId > 0
           && SupportedResourceTypes.Contains(resource.ResourceType);
}

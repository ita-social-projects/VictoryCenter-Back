using Microsoft.Extensions.DependencyInjection;
using VictoryCenter.BLL.Constants;
using VictoryCenter.BLL.DTOs.Concurrency.WebSocket;
using VictoryCenter.BLL.Interfaces.Concurrency;

namespace VictoryCenter.IntegrationTests.Utils;

public sealed class ContentLockTestHandler : DelegatingHandler
{
    private const string TestAdminEmail = "testadmin@victorycenter.com";

    private static readonly IReadOnlyDictionary<string, string> ResourceTypes =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["CompanyProfile"] = ContentLockConstants.CompanyProfileResourceType,
            ["CorrespondentBankDetails"] = ContentLockConstants.CorrespondentBankDetailsResourceType,
            ["EventNewsCategories"] = ContentLockConstants.EventNewsCategoryResourceType,
            ["EventsPage"] = ContentLockConstants.EventsPageResourceType,
            ["Faq"] = ContentLockConstants.FaqQuestionResourceType,
            ["FeedbackHistories"] = ContentLockConstants.FeedbackHistoryResourceType,
            ["FeedbackReviews"] = ContentLockConstants.FeedbackReviewResourceType,
            ["ForeignBankDetails"] = ContentLockConstants.ForeignBankDetailsResourceType,
            ["HippotherapyLandingPage"] = ContentLockConstants.HippotherapyLandingPageResourceType,
            ["HippotherapyPage"] = ContentLockConstants.HippotherapyLandingPageResourceType,
            ["HippotherapyProgramCategories"] = ContentLockConstants.HippotherapyProgramCategoryResourceType,
            ["HippotherapyPrograms"] = ContentLockConstants.HippotherapyProgramResourceType,
            ["History"] = ContentLockConstants.HistoryResourceType,
            ["Image"] = ContentLockConstants.ImageResourceType,
            ["MainPage"] = ContentLockConstants.MainPageResourceType,
            ["LocalizationLanguage"] = ContentLockConstants.LocalizationLanguageResourceType,
            ["Partners"] = ContentLockConstants.PartnerSectionResourceType,
            ["PartnerSectionLocalizations"] = ContentLockConstants.PartnerSectionResourceType,
            ["PartnersPageBannerLocalizations"] = ContentLockConstants.PartnerSectionResourceType,
            ["PdfReports"] = ContentLockConstants.ReportDataResourceType,
            ["PdfSection"] = ContentLockConstants.ReportDataResourceType,
            ["PdfSectionLocalizations"] = ContentLockConstants.ReportDataResourceType,
            ["Report"] = ContentLockConstants.ReportDataResourceType,
            ["ReportFundsExpendituresCategories"] = ContentLockConstants.ReportDataResourceType,
            ["ReportFundsExpendituresCategoryLocalizations"] = ContentLockConstants.ReportDataResourceType,
            ["ReportFundsExpendituresPublish"] = ContentLockConstants.ReportDataResourceType,
            ["ReportFundsExpendituresRecords"] = ContentLockConstants.ReportDataResourceType,
            ["ReportFundsExpendituresSettings"] = ContentLockConstants.ReportDataResourceType,
            ["ReportFundsExpendituresSettingsLocalizations"] = ContentLockConstants.ReportDataResourceType,
            ["ReportProgramExpendituresRecords"] = ContentLockConstants.ReportDataResourceType,
            ["SupportOptions"] = ContentLockConstants.SupportOptionsResourceType,
            ["TeamCategories"] = ContentLockConstants.TeamCategoryResourceType,
            ["TeamCategoryLocalizations"] = ContentLockConstants.TeamCategoryResourceType,
            ["TeamMembers"] = ContentLockConstants.TeamMemberResourceType,
            ["TeamMemberLocalizations"] = ContentLockConstants.TeamMemberResourceType,
            ["UahBankDetails"] = ContentLockConstants.UahBankDetailsResourceType,
            ["VideoReviews"] = ContentLockConstants.VideoReviewResourceType,
            ["VideoReviewLocalizations"] = ContentLockConstants.VideoReviewResourceType,
            ["WhoWeAre"] = ContentLockConstants.WhoWeAreContentResourceType,
            ["WhoWeAreContentLocalizations"] = ContentLockConstants.WhoWeAreContentResourceType,
            ["EventNewsCategoryLocalizations"] = ContentLockConstants.EventNewsCategoryResourceType,
            ["EventsIntroSectionLocalizations"] = ContentLockConstants.EventsPageResourceType,
            ["FaqQuestionLocalizations"] = ContentLockConstants.FaqQuestionResourceType,
            ["FeedbackHistoryLocalizations"] = ContentLockConstants.FeedbackHistoryResourceType,
            ["FeedbackReviewLocalizations"] = ContentLockConstants.FeedbackReviewResourceType,
            ["HippotherapyLandingPageAdvantagesSectionLocalizations"] = ContentLockConstants.HippotherapyLandingPageResourceType,
            ["HippotherapyLandingPageAnalysisSectionLocalizations"] = ContentLockConstants.HippotherapyLandingPageResourceType,
            ["HippotherapyLandingPageAnotherQuoteSectionLocalizations"] = ContentLockConstants.HippotherapyLandingPageResourceType,
            ["HippotherapyLandingPageDescriptionSectionLocalizations"] = ContentLockConstants.HippotherapyLandingPageResourceType,
            ["HippotherapyLandingPageEthicsSectionLocalizations"] = ContentLockConstants.HippotherapyLandingPageResourceType,
            ["HippotherapyLandingPageHippoventionCenterSectionLocalizations"] = ContentLockConstants.HippotherapyLandingPageResourceType,
            ["HippotherapyLandingPageHippoventionSectionLocalizations"] = ContentLockConstants.HippotherapyLandingPageResourceType,
            ["HippotherapyLandingPageIntroSectionLocalizations"] = ContentLockConstants.HippotherapyLandingPageResourceType,
            ["HippotherapyLandingPageParticipantsSectionLocalizations"] = ContentLockConstants.HippotherapyLandingPageResourceType,
            ["HippotherapyLandingPageQuoteSectionLocalizations"] = ContentLockConstants.HippotherapyLandingPageResourceType,
            ["HippotherapyLandingPageScientificReferencesSectionLocalizations"] = ContentLockConstants.HippotherapyLandingPageResourceType,
            ["HippotherapyProgramCategoryLocalizations"] = ContentLockConstants.HippotherapyProgramCategoryResourceType,
            ["HippotherapyProgramLocalizations"] = ContentLockConstants.HippotherapyProgramResourceType,
            ["HistoryLocalizations"] = ContentLockConstants.HistoryResourceType,
            ["MainPageLocalizations"] = ContentLockConstants.MainPageResourceType,
        };

    private readonly IContentLockManager _lockManager;

    public ContentLockTestHandler(IServiceProvider serviceProvider)
    {
        _lockManager = serviceProvider.GetRequiredService<IContentLockManager>();
    }

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        if (!IsWriteRequest(request.Method)
            || request.Headers.Contains(ContentLockConstants.LockIdHeader)
            || request.RequestUri is null
            || !TryGetResource(request.RequestUri, out var resource))
        {
            return await base.SendAsync(request, cancellationToken);
        }

        var connectionId = Guid.NewGuid().ToString("N");
        var acquisition = _lockManager.Acquire(resource, TestAdminEmail, connectionId);
        if (!acquisition.Acquired || acquisition.LockId is null)
        {
            throw new InvalidOperationException($"Unable to acquire test content lock for {resource.Key}.");
        }

        request.Headers.Add(ContentLockConstants.LockIdHeader, acquisition.LockId);
        request.Headers.Add(ContentLockConstants.ConnectionIdHeader, connectionId);
        try
        {
            return await base.SendAsync(request, cancellationToken);
        }
        finally
        {
            _lockManager.Release(acquisition.LockId, resource, TestAdminEmail, connectionId);
        }
    }

    private static bool IsWriteRequest(HttpMethod method)
        => method == HttpMethod.Post
           || method == HttpMethod.Put
           || method == HttpMethod.Delete
           || method.Method.Equals("PATCH", StringComparison.OrdinalIgnoreCase);

    private static bool TryGetResource(Uri uri, out ContentLockResourceDto resource)
    {
        var path = uri.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (path.Length >= 2
            && string.Equals(path[0], "api", StringComparison.OrdinalIgnoreCase)
            && !path.Contains("preview-ticket", StringComparer.OrdinalIgnoreCase))
        {
            if (string.Equals(path[1], "EventNews", StringComparison.OrdinalIgnoreCase)
                || string.Equals(path[1], "EventNewsLocalizations", StringComparison.OrdinalIgnoreCase))
            {
                if (path.Length >= 3 && long.TryParse(path[2], out var eventNewsId) && eventNewsId > 0)
                {
                    resource = new ContentLockResourceDto
                    {
                        ResourceType = ContentLockConstants.EventNewsResourceType,
                        ResourceId = eventNewsId,
                    };
                    return true;
                }

                resource = default!;
                return false;
            }

            if (ResourceTypes.TryGetValue(path[1], out var resourceType))
            {
                resource = new ContentLockResourceDto
                {
                    ResourceType = resourceType,
                    ResourceId = 1,
                };
                return true;
            }
        }

        resource = default!;
        return false;
    }
}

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
            ["HippotherapyProgramCategories"] = ContentLockConstants.HippotherapyProgramCategoryResourceType,
            ["HippotherapyPrograms"] = ContentLockConstants.HippotherapyProgramResourceType,
            ["History"] = ContentLockConstants.HistoryResourceType,
            ["Image"] = ContentLockConstants.ImageResourceType,
            ["MainPage"] = ContentLockConstants.MainPageResourceType,
            ["Partners"] = ContentLockConstants.PartnerSectionResourceType,
            ["PdfReports"] = ContentLockConstants.ReportDataResourceType,
            ["PdfSection"] = ContentLockConstants.ReportDataResourceType,
            ["Report"] = ContentLockConstants.ReportDataResourceType,
            ["ReportFundsExpendituresCategories"] = ContentLockConstants.ReportDataResourceType,
            ["ReportFundsExpendituresPublish"] = ContentLockConstants.ReportDataResourceType,
            ["ReportFundsExpendituresRecords"] = ContentLockConstants.ReportDataResourceType,
            ["ReportFundsExpendituresSettings"] = ContentLockConstants.ReportDataResourceType,
            ["ReportProgramExpendituresRecords"] = ContentLockConstants.ReportDataResourceType,
            ["SupportOptions"] = ContentLockConstants.SupportOptionsResourceType,
            ["TeamCategories"] = ContentLockConstants.TeamCategoryResourceType,
            ["TeamMembers"] = ContentLockConstants.TeamMemberResourceType,
            ["UahBankDetails"] = ContentLockConstants.UahBankDetailsResourceType,
            ["VideoReviews"] = ContentLockConstants.VideoReviewResourceType,
            ["WhoWeAre"] = ContentLockConstants.WhoWeAreContentResourceType,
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
            ["LocalizationLanguage"] = ContentLockConstants.LocalizationLanguageResourceType,
            ["MainPageLocalizations"] = ContentLockConstants.MainPageResourceType,
            ["PartnerSectionLocalizations"] = ContentLockConstants.PartnerSectionResourceType,
            ["PartnersPageBannerLocalizations"] = ContentLockConstants.PartnerSectionResourceType,
            ["PdfSectionLocalizations"] = ContentLockConstants.ReportDataResourceType,
            ["ReportFundsExpendituresCategoryLocalizations"] = ContentLockConstants.ReportDataResourceType,
            ["ReportFundsExpendituresSettingsLocalizations"] = ContentLockConstants.ReportDataResourceType,
            ["TeamCategoryLocalizations"] = ContentLockConstants.TeamCategoryResourceType,
            ["TeamMemberLocalizations"] = ContentLockConstants.TeamMemberResourceType,
            ["VideoReviewLocalizations"] = ContentLockConstants.VideoReviewResourceType,
            ["WhoWeAreContentLocalizations"] = ContentLockConstants.WhoWeAreContentResourceType,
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
            || !TryGetResourceType(request.RequestUri, out var resourceType))
        {
            return await base.SendAsync(request, cancellationToken);
        }

        var resource = new ContentLockResourceDto { ResourceType = resourceType, ResourceId = 1 };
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

    private static bool TryGetResourceType(Uri uri, out string resourceType)
    {
        var path = uri.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (path.Length >= 2
            && string.Equals(path[0], "api", StringComparison.OrdinalIgnoreCase)
            && !string.Equals(path[1], "EventNews", StringComparison.OrdinalIgnoreCase)
            && !string.Equals(path[1], "EventNewsLocalizations", StringComparison.OrdinalIgnoreCase)
            && !path.Contains("preview-ticket", StringComparer.OrdinalIgnoreCase))
        {
            return ResourceTypes.TryGetValue(path[1], out resourceType!);
        }

        resourceType = string.Empty;
        return false;
    }
}

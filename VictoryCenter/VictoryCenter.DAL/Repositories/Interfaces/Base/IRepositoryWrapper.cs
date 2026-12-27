using Microsoft.EntityFrameworkCore.Storage;
using VictoryCenter.DAL.Entities;
using VictoryCenter.DAL.Repositories.Interfaces.BackupReportFundsExpenditures;
using VictoryCenter.DAL.Repositories.Interfaces.BlockTitles;
using VictoryCenter.DAL.Repositories.Interfaces.CompanyProfile;
using VictoryCenter.DAL.Repositories.Interfaces.Donate;
using VictoryCenter.DAL.Repositories.Interfaces.EventNews;
using VictoryCenter.DAL.Repositories.Interfaces.EventNewsCategories;
using VictoryCenter.DAL.Repositories.Interfaces.EventsIntroSections;
using VictoryCenter.DAL.Repositories.Interfaces.FaqPlacements;
using VictoryCenter.DAL.Repositories.Interfaces.FaqQuestions;
using VictoryCenter.DAL.Repositories.Interfaces.FeedbackHistories;
using VictoryCenter.DAL.Repositories.Interfaces.MediaCoverageItems;
using VictoryCenter.DAL.Repositories.Interfaces.ScientificPublications;
using VictoryCenter.DAL.Repositories.Interfaces.Localization.ScientificPublications;
using VictoryCenter.DAL.Repositories.Interfaces.FeedbackReviews;
using VictoryCenter.DAL.Repositories.Interfaces.HippotherapyLandingPages;
using VictoryCenter.DAL.Repositories.Interfaces.HippotherapyProgramCategories;
using VictoryCenter.DAL.Repositories.Interfaces.HippotherapyPrograms;
using VictoryCenter.DAL.Repositories.Interfaces.HistorySections;
using VictoryCenter.DAL.Repositories.Interfaces.Localization.CompanyProfile;
using VictoryCenter.DAL.Repositories.Interfaces.Localization.EventNews;
using VictoryCenter.DAL.Repositories.Interfaces.Localization.EventNewsCategories;
using VictoryCenter.DAL.Repositories.Interfaces.Localization.EventsIntroSections;
using VictoryCenter.DAL.Repositories.Interfaces.Localization.FaqQuestions;
using VictoryCenter.DAL.Repositories.Interfaces.Localization.FeedbackHistories;
using VictoryCenter.DAL.Repositories.Interfaces.Localization.MediaCoverageItems;
using VictoryCenter.DAL.Repositories.Interfaces.Localization.FeedbackReviews;
using VictoryCenter.DAL.Repositories.Interfaces.Localization.HippotherapyLandingPage;
using VictoryCenter.DAL.Repositories.Interfaces.Localization.HippotherapyProgramCategories;
using VictoryCenter.DAL.Repositories.Interfaces.Localization.HippotherapyPrograms;
using VictoryCenter.DAL.Repositories.Interfaces.Localization.History;
using VictoryCenter.DAL.Repositories.Interfaces.Localization.Languages;
using VictoryCenter.DAL.Repositories.Interfaces.Localization.MainPage;
using VictoryCenter.DAL.Repositories.Interfaces.Localization.Partners;
using VictoryCenter.DAL.Repositories.Interfaces.Localization.PdfSection;
using VictoryCenter.DAL.Repositories.Interfaces.Localization.ReportFundsExpendituresCategories;
using VictoryCenter.DAL.Repositories.Interfaces.Localization.ReportFundsExpendituresSettings;
using VictoryCenter.DAL.Repositories.Interfaces.Localization.TeamCategories;
using VictoryCenter.DAL.Repositories.Interfaces.Localization.TeamMembers;
using VictoryCenter.DAL.Repositories.Interfaces.Localization.VideoReviews;
using VictoryCenter.DAL.Repositories.Interfaces.Localization.WhoWeAreContents;
using VictoryCenter.DAL.Repositories.Interfaces.MainPage;
using VictoryCenter.DAL.Repositories.Interfaces.Media;
using VictoryCenter.DAL.Repositories.Interfaces.Partners;
using VictoryCenter.DAL.Repositories.Interfaces.PdfSection;
using VictoryCenter.DAL.Repositories.Interfaces.PublishedReportFundsExpendituresRecords;
using VictoryCenter.DAL.Repositories.Interfaces.PublishedReportFundsExpendituresSnapshot;
using VictoryCenter.DAL.Repositories.Interfaces.PublishedReportProgramExpendituresRecords;
using VictoryCenter.DAL.Repositories.Interfaces.RefreshTokenSessions;
using VictoryCenter.DAL.Repositories.Interfaces.ReportFundsExpendituresCategories;
using VictoryCenter.DAL.Repositories.Interfaces.ReportFundsExpendituresRecords;
using VictoryCenter.DAL.Repositories.Interfaces.ReportFundsExpendituresSettings;
using VictoryCenter.DAL.Repositories.Interfaces.ReportMediaSettings;
using VictoryCenter.DAL.Repositories.Interfaces.ReportProgramExpendituresRecords;
using VictoryCenter.DAL.Repositories.Interfaces.TeamCategories;
using VictoryCenter.DAL.Repositories.Interfaces.TeamMembers;
using VictoryCenter.DAL.Repositories.Interfaces.VideoReviews;
using VictoryCenter.DAL.Repositories.Interfaces.SectionVisibilities;
using VictoryCenter.DAL.Repositories.Interfaces.VisitorPages;
using VictoryCenter.DAL.Repositories.Interfaces.WhoWeAreContents;
using VictoryCenter.DAL.Repositories.Interfaces.WhoWeAreSections;

namespace VictoryCenter.DAL.Repositories.Interfaces.Base;

public interface IRepositoryWrapper
{
    ITeamCategoriesRepository TeamCategoriesRepository { get; }
    IFaqPlacementsRepository FaqPlacementsRepository { get; }
    IFaqQuestionsRepository FaqQuestionsRepository { get; }
    ITeamMembersRepository TeamMembersRepository { get; }
    IVisitorPagesRepository VisitorPagesRepository { get; }
    IImageRepository ImageRepository { get; }
    IPdfReportRepository PdfReportRepository { get; }
    IPdfSectionRepository PdfSectionRepository { get; }
    IHippotherapyProgramCategoriesRepository HippotherapyProgramCategoriesRepository { get; }
    IHippotherapyProgramsRepository HippotherapyProgramsRepository { get; }
    ILocalizationLanguagesRepository LocalizationLanguagesRepository { get; }
    IPdfSectionLocalizationsRepository PdfSectionLocalizationsRepository { get; }
    ITeamMemberLocalizationsRepository TeamMemberLocalizationsRepository { get; }
    IUahBankDetailsRepository UahBankDetailsRepository { get; }
    IForeignBankDetailsRepository ForeignBankDetailsRepository { get; }
    ICorrespondentBankDetailsRepository CorrespondentBankDetailsRepository { get; }
    ISupportOptionsRepository SupportOptionsRepository { get; }
    IWhoWeAreContentsRepository WhoWeAreContentsRepository { get; }
    IWhoWeAreContentLocalizationsRepository WhoWeAreContentLocalizationsRepository { get; }
    IWhoWeAreSectionsRepository WhoWeAreSectionsRepository { get; }
    IFaqQuestionLocalizationsRepository FaqQuestionLocalizationsRepository { get; }
    IPartnerRepository PartnerRepository { get; }
    IPartnerSectionsRepository PartnerSectionsRepository { get; }
    IPartnersPageBannersRepository PartnersPageBannersRepository { get; }
    IPartnersPageBannerLocalizationsRepository PartnersPageBannerLocalizationsRepository { get; }
    IPartnerSectionLocalizationsRepository PartnerSectionLocalizationsRepository { get; }
    IPartnerLocalizationsRepository PartnerLocalizationsRepository { get; }
    IHippotherapyProgramsLocalizationsRepository HippotherapyProgramsLocalizationsRepository { get; }
    IProgramSectionContentsRepository ProgramSectionContentsRepository { get; }
    IProgramSectionContentLocalizationsRepository ProgramSectionContentLocalizationsRepository { get; }

    ITeamCategoryLocalizationsRepository TeamCategoryLocalizationsRepository { get; }

    IReportFundsExpendituresCategoryLocalizationsRepository ReportFundsExpendituresCategoryLocalizationsRepository { get; }

    IHippotherapyProgramCategoryLocalizationsRepository HippotherapyProgramCategoryLocalizationsRepository { get; }

    IHippotherapyLandingPageIntroSectionLocalizationsRepository HippotherapyLandingPageIntroSectionLocalizationsRepository { get; }

    IHippotherapyLandingPageDescriptionSectionLocalizationsRepository HippotherapyLandingPageDescriptionSectionLocalizationsRepository { get; }
    IHippotherapyLandingPageHippoventionSectionLocalizationsRepository HippotherapyLandingPageHippoventionSectionLocalizationsRepository { get; }
    IHippotherapyLandingPageAnalysisSectionLocalizationsRepository HippotherapyLandingPageAnalysisSectionLocalizationsRepository { get; }
    IHippotherapyLandingPageScientificReferencesSectionLocalizationsRepository HippotherapyLandingPageScientificReferencesSectionLocalizationsRepository { get; }
    IHippotherapyLandingPageScientificReferenceLocalizationsRepository HippotherapyLandingPageScientificReferenceLocalizationsRepository { get; }
    IHippotherapyLandingPageEthicsSectionLocalizationsRepository HippotherapyLandingPageEthicsSectionLocalizationsRepository { get; }
    IHippotherapyLandingPageEthicsPrincipleLocalizationsRepository HippotherapyLandingPageEthicsPrincipleLocalizationsRepository { get; }
    IHippotherapyLandingPageQuoteSectionLocalizationsRepository HippotherapyLandingPageQuoteSectionLocalizationsRepository { get; }
    IHippotherapyLandingPageAnotherQuoteSectionLocalizationsRepository HippotherapyLandingPageAnotherQuoteSectionLocalizationsRepository { get; }
    IHippotherapyLandingPageParticipantsSectionLocalizationsRepository HippotherapyLandingPageParticipantsSectionLocalizationsRepository { get; }
    IHippotherapyLandingPageParticipantCardLocalizationsRepository HippotherapyLandingPageParticipantCardLocalizationsRepository { get; }
    IHippotherapyLandingPageHippoventionCenterSectionLocalizationsRepository HippotherapyLandingPageHippoventionCenterSectionLocalizationsRepository { get; }
    IHippotherapyLandingPageAdvantagesSectionLocalizationsRepository HippotherapyLandingPageAdvantagesSectionLocalizationsRepository { get; }
    IHippotherapyLandingPageAdvantageCardLocalizationsRepository HippotherapyLandingPageAdvantageCardLocalizationsRepository { get; }

    IReportFundsExpendituresSettingsLocalizationsRepository ReportFundsExpendituresSettingsLocalizationsRepository { get; }

    IChangedLivesBlockRepository ChangedLivesBlockRepository { get; }

    ICollectedFundsBlockRepository CollectedFundsBlockRepository { get; }

    IReportProgramOutcomesRepository ReportProgramOutcomesRepository { get; }

    IReportFundsExpendituresCategoriesRepository ReportFundsExpendituresCategoriesRepository { get; }
    IReportFundsExpendituresRecordsRepository ReportFundsExpendituresRecordsRepository { get; }
    IReportFundsExpendituresSettingsRepository ReportFundsExpendituresSettingsRepository { get; }

    IReportProgramExpendituresRecordsRepository ReportProgramExpendituresRecordsRepository { get; }

    IPublishedReportFundsExpendituresRecordsRepository PublishedReportFundsExpendituresRecordsRepository { get; }
    IPublishedReportProgramExpendituresRecordsRepository PublishedReportProgramExpendituresRecordsRepository { get; }
    IPublishedReportFundsExpendituresSnapshotRepository PublishedReportFundsExpendituresSnapshotRepository { get; }

    IBackupReportFundsExpendituresSettingsRepository BackupReportFundsExpendituresSettingsRepository { get; }
    IBackupReportFundsExpendituresSettingsLocalizationsRepository BackupReportFundsExpendituresSettingsLocalizationsRepository { get; }
    IBackupReportFundsExpendituresRecordsRepository BackupReportFundsExpendituresRecordsRepository { get; }
    IBackupReportProgramExpendituresRecordsRepository BackupReportProgramExpendituresRecordsRepository { get; }

    ICompanyProfileRepository CompanyProfileRepository { get; }
    ICompanyProfileContactRepository CompanyProfileContactRepository { get; }
    ICompanyProfileRequisiteRepository CompanyProfileRequisiteRepository { get; }
    ICompanyProfileContactLocalizationsRepository CompanyProfileContactLocalizationsRepository { get; }
    ICompanyProfileRequisiteLocalizationsRepository CompanyProfileRequisiteLocalizationsRepository { get; }

    IMainPageRepository MainPageRepository { get; }
    IMainAboutUsRepository MainAboutUsRepository { get; }
    IMainPartnersRepository MainPartnersRepository { get; }
    IMainDonationsRepository MainDonationsRepository { get; }
    IMainPageLocalizationsRepository MainPageLocalizationsRepository { get; }
    IMainAboutUsLocalizationsRepository MainAboutUsLocalizationsRepository { get; }
    IMainPartnersLocalizationsRepository MainPartnersLocalizationsRepository { get; }
    IMainDonationsLocalizationsRepository MainDonationsLocalizationsRepository { get; }
    IImpactStatisticsRepository ImpactStatisticsRepository { get; }
    IImpactStatisticsLocalizationsRepository ImpactStatisticsLocalizationsRepository { get; }
    IMetricRepository MetricRepository { get; }
    IMetricLocalizationsRepository MetricLocalizationsRepository { get; }
    IHistorySectionsRepository HistorySectionsRepository { get; }
    IHistorySectionContentsRepository HistorySectionContentsRepository { get; }
    IHistorySectionContentLocalizationsRepository HistorySectionContentLocalizationsRepository { get; }

    IEventNewsRepository EventNewsRepository { get; }
    IEventNewsLocalizationsRepository EventNewsLocalizationsRepository { get; }
    IEventNewsCategoryRepository EventNewsCategoryRepository { get; }
    IEventNewsCategoryLocalizationsRepository EventNewsCategoryLocalizationsRepository { get; }
    IEventsIntroSectionsRepository EventsIntroSectionsRepository { get; }
    IEventsIntroSectionLocalizationsRepository EventsIntroSectionLocalizationsRepository { get; }
    ISectionVisibilitiesRepository SectionVisibilitiesRepository { get; }
    IFeedbackReviewsRepository FeedbackReviewsRepository { get; }
    IFeedbackReviewLocalizationsRepository FeedbackReviewLocalizationsRepository { get; }

    IHippotherapyLandingPagesRepository HippotherapyLandingPagesRepository { get; }
    IHippotherapyLandingPageScientificReferencesRepository HippotherapyLandingPageScientificReferencesRepository { get; }
    IHippotherapyLandingPageIntroSectionsRepository HippotherapyLandingPageIntroSectionsRepository { get; }
    IHippotherapyLandingPageDescriptionSectionsRepository HippotherapyLandingPageDescriptionSectionsRepository { get; }
    IHippotherapyLandingPageHippoventionSectionsRepository HippotherapyLandingPageHippoventionSectionsRepository { get; }
    IHippotherapyLandingPageAnalysisSectionsRepository HippotherapyLandingPageAnalysisSectionsRepository { get; }
    IHippotherapyLandingPageScientificReferencesSectionsRepository HippotherapyLandingPageScientificReferencesSectionsRepository { get; }
    IHippotherapyLandingPageEthicsSectionsRepository HippotherapyLandingPageEthicsSectionsRepository { get; }
    IHippotherapyLandingPageEthicsPrinciplesRepository HippotherapyLandingPageEthicsPrinciplesRepository { get; }
    IHippotherapyLandingPageQuoteSectionsRepository HippotherapyLandingPageQuoteSectionsRepository { get; }
    IHippotherapyLandingPageAnotherQuoteSectionsRepository HippotherapyLandingPageAnotherQuoteSectionsRepository { get; }
    IHippotherapyLandingPageParticipantsSectionsRepository HippotherapyLandingPageParticipantsSectionsRepository { get; }
    IHippotherapyLandingPageParticipantCardsRepository HippotherapyLandingPageParticipantCardsRepository { get; }
    IHippotherapyLandingPageHippoventionCenterSectionsRepository HippotherapyLandingPageHippoventionCenterSectionsRepository { get; }
    IHippotherapyLandingPageAdvantagesSectionsRepository HippotherapyLandingPageAdvantagesSectionsRepository { get; }
    IHippotherapyLandingPageAdvantageCardsRepository HippotherapyLandingPageAdvantageCardsRepository { get; }
    IFeedbackHistoriesRepository FeedbackHistoriesRepository { get; }
    IFeedbackHistoryLocalizationsRepository FeedbackHistoryLocalizationsRepository { get; }

    IVideoReviewsRepository VideoReviewsRepository { get; }
    IVideoReviewLocalizationsRepository VideoReviewLocalizationsRepository { get; }

    IMediaCoverageItemsRepository MediaCoverageItemsRepository { get; }
    IMediaCoverageItemLocalizationsRepository MediaCoverageItemLocalizationsRepository { get; }

    IScientificPublicationsRepository ScientificPublicationsRepository { get; }
    IScientificPublicationLocalizationsRepository ScientificPublicationLocalizationsRepository { get; }

    IBlockTitlesRepository BlockTitlesRepository { get; }

    IRefreshTokenSessionRepository RefreshTokenSessionRepository { get; }

    IRepositoryBase<TEntity> GetRepository<TEntity>()
        where TEntity : class;

    /// <summary>Adds an audit log entry. Audit entries are append-only and cannot be updated or deleted.</summary>
    /// <param name="auditLog">The audit log entry to add.</param>
    void AddAuditLog(AuditLog auditLog);

    int SaveChanges();

    Task<int> SaveChangesAsync();

    Task ReloadAsync<TEntity>(TEntity entity, CancellationToken cancellationToken = default)
        where TEntity : class;

    /// <summary>Begins an explicit EF Core database transaction on the single underlying connection, avoiding MSDTC escalation.</summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>An <see cref="IDbContextTransaction"/> that must be committed or disposed.</returns>
    Task<IDbContextTransaction> BeginTransactionAsync(CancellationToken cancellationToken = default);

    /// <summary>Begins an explicit EF Core transaction with the requested relational isolation level.</summary>
    /// <param name="isolationLevel">The isolation level for the relational transaction.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>An <see cref="IDbContextTransaction"/> that must be committed or disposed.</returns>
    Task<IDbContextTransaction> BeginTransactionAsync(
        System.Data.IsolationLevel isolationLevel,
        CancellationToken cancellationToken);
}

using System.Reflection;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using VictoryCenter.DAL.Data;
using VictoryCenter.DAL.Entities;
using VictoryCenter.DAL.Repositories.Interfaces.BackupReportFundsExpenditures;
using VictoryCenter.DAL.Repositories.Interfaces.Base;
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
using VictoryCenter.DAL.Repositories.Realizations.BackupReportFundsExpenditures;
using VictoryCenter.DAL.Repositories.Realizations.BlockTitles;
using VictoryCenter.DAL.Repositories.Realizations.CompanyProfile;
using VictoryCenter.DAL.Repositories.Realizations.Donate;
using VictoryCenter.DAL.Repositories.Realizations.EventNews;
using VictoryCenter.DAL.Repositories.Realizations.EventNewsCategories;
using VictoryCenter.DAL.Repositories.Realizations.EventsIntroSections;
using VictoryCenter.DAL.Repositories.Realizations.FaqPlacements;
using VictoryCenter.DAL.Repositories.Realizations.FaqQuestions;
using VictoryCenter.DAL.Repositories.Realizations.FeedbackHistories;
using VictoryCenter.DAL.Repositories.Realizations.MediaCoverageItems;
using VictoryCenter.DAL.Repositories.Realizations.ScientificPublications;
using VictoryCenter.DAL.Repositories.Realizations.Localization.ScientificPublications;
using VictoryCenter.DAL.Repositories.Realizations.FeedbackReviews;
using VictoryCenter.DAL.Repositories.Realizations.HippotherapyLandingPages;
using VictoryCenter.DAL.Repositories.Realizations.HippotherapyProgramCategories;
using VictoryCenter.DAL.Repositories.Realizations.HippotherapyPrograms;
using VictoryCenter.DAL.Repositories.Realizations.HistorySections;
using VictoryCenter.DAL.Repositories.Realizations.Localization.CompanyProfile;
using VictoryCenter.DAL.Repositories.Realizations.Localization.EventNews;
using VictoryCenter.DAL.Repositories.Realizations.Localization.EventNewsCategories;
using VictoryCenter.DAL.Repositories.Realizations.Localization.EventsIntroSections;
using VictoryCenter.DAL.Repositories.Realizations.Localization.FaqQuestions;
using VictoryCenter.DAL.Repositories.Realizations.Localization.FeedbackHistories;
using VictoryCenter.DAL.Repositories.Realizations.Localization.MediaCoverageItems;
using VictoryCenter.DAL.Repositories.Realizations.Localization.FeedbackReviews;
using VictoryCenter.DAL.Repositories.Realizations.Localization.HippotherapyLandingPage;
using VictoryCenter.DAL.Repositories.Realizations.Localization.HippotherapyProgramCategories;
using VictoryCenter.DAL.Repositories.Realizations.Localization.HippotherapyPrograms;
using VictoryCenter.DAL.Repositories.Realizations.Localization.History;
using VictoryCenter.DAL.Repositories.Realizations.Localization.Languages;
using VictoryCenter.DAL.Repositories.Realizations.Localization.MainPage;
using VictoryCenter.DAL.Repositories.Realizations.Localization.Partners;
using VictoryCenter.DAL.Repositories.Realizations.Localization.PdfSection;
using VictoryCenter.DAL.Repositories.Realizations.Localization.ReportFundsExpendituresCategories;
using VictoryCenter.DAL.Repositories.Realizations.Localization.ReportFundsExpendituresSettings;
using VictoryCenter.DAL.Repositories.Realizations.Localization.TeamCategories;
using VictoryCenter.DAL.Repositories.Realizations.Localization.TeamMembers;
using VictoryCenter.DAL.Repositories.Realizations.Localization.VideoReviews;
using VictoryCenter.DAL.Repositories.Realizations.Localization.WhoWeAreContents;
using VictoryCenter.DAL.Repositories.Realizations.MainPage;
using VictoryCenter.DAL.Repositories.Realizations.Media;
using VictoryCenter.DAL.Repositories.Realizations.Partners;
using VictoryCenter.DAL.Repositories.Realizations.PdfSection;
using VictoryCenter.DAL.Repositories.Realizations.PublishedReportFundsExpendituresRecords;
using VictoryCenter.DAL.Repositories.Realizations.PublishedReportFundsExpendituresSnapshot;
using VictoryCenter.DAL.Repositories.Realizations.PublishedReportProgramExpendituresRecords;
using VictoryCenter.DAL.Repositories.Realizations.RefreshTokenSessions;
using VictoryCenter.DAL.Repositories.Realizations.ReportFundsExpendituresCategories;
using VictoryCenter.DAL.Repositories.Realizations.ReportFundsExpendituresRecords;
using VictoryCenter.DAL.Repositories.Realizations.ReportFundsExpendituresSettings;
using VictoryCenter.DAL.Repositories.Realizations.ReportMediaSettings;
using VictoryCenter.DAL.Repositories.Realizations.ReportProgramExpendituresRecords;
using VictoryCenter.DAL.Repositories.Realizations.TeamCategories;
using VictoryCenter.DAL.Repositories.Realizations.TeamMembers;
using VictoryCenter.DAL.Repositories.Realizations.VideoReviews;
using VictoryCenter.DAL.Repositories.Realizations.SectionVisibilities;
using VictoryCenter.DAL.Repositories.Realizations.VisitorPages;
using VictoryCenter.DAL.Repositories.Realizations.WhoWeAreContents;
using VictoryCenter.DAL.Repositories.Realizations.WhoWeAreSections;

namespace VictoryCenter.DAL.Repositories.Realizations.Base;

public class RepositoryWrapper : IRepositoryWrapper
{
    private readonly VictoryCenterDbContext _victoryCenterDbContext;

    private ITeamCategoriesRepository? _categoriesRepository;
    private IChangedLivesBlockRepository? _changedLivesBlockRepository;
    private ICollectedFundsBlockRepository? _collectedFundsBlockRepository;
    private IReportProgramOutcomesRepository? _reportProgramOutcomesRepository;
    private ICompanyProfileContactLocalizationsRepository? _companyProfileContactLocalizationsRepository;
    private ICompanyProfileContactRepository? _companyProfileContactRepository;
    private ICompanyProfileRepository? _companyProfileRepository;
    private ICompanyProfileRequisiteLocalizationsRepository? _companyProfileRequisiteLocalizationsRepository;
    private ICompanyProfileRequisiteRepository? _companyProfileRequisiteRepository;
    private ICorrespondentBankDetailsRepository? _correspondentBankDetailsRepository;
    private IFaqPlacementsRepository? _faqPlacementsRepository;
    private IFaqQuestionLocalizationsRepository? _faqQuestionLocalizationsRepository;
    private IFaqQuestionsRepository? _faqQuestionsRepository;
    private IForeignBankDetailsRepository? _foreignBankDetailsRepository;
    private IHippotherapyProgramsRepository? _hippotherapyProgramsRepository;
    private IImageRepository? _imageRepository;
    private ILocalizationLanguagesRepository? _localizationLanguagesRepository;
    private IPartnerRepository? _partnerRepository;
    private IPartnerSectionsRepository? _partnerSectionRepository;
    private IPartnersPageBannersRepository? _partnersPageBannersRepository;
    private IPartnersPageBannerLocalizationsRepository? _partnersPageBannerLocalizationsRepository;
    private IPartnerSectionLocalizationsRepository? _partnerSectionLocalizationsRepository;
    private IPartnerLocalizationsRepository? _partnerLocalizationsRepository;
    private IPdfReportRepository? _pdfReportRepository;
    private IPdfSectionLocalizationsRepository? _pdfSectionLocalizationsRepository;
    private IPdfSectionRepository? _pdfSectionRepository;
    private IHippotherapyProgramCategoriesRepository? _programCategoriesRepository;
    private IProgramSectionContentLocalizationsRepository? _programSectionContentLocalizationsRepository;
    private IProgramSectionContentsRepository? _programSectionContentsRepository;
    private IHippotherapyProgramsLocalizationsRepository? _programsLocalizationsRepository;
    private IReportFundsExpendituresCategoriesRepository? _reportFundsExpendituresCategoriesRepository;
    private IReportFundsExpendituresRecordsRepository? _reportFundsExpendituresRecordsRepository;
    private IReportFundsExpendituresSettingsRepository? _reportFundsExpendituresSettingsRepository;
    private IReportProgramExpendituresRecordsRepository? _reportProgramExpendituresRecordsRepository;
    private ISupportOptionsRepository? _supportOptionsRepository;
    private ITeamCategoryLocalizationsRepository? _teamCategoryLocalizationsRepository;
    private IReportFundsExpendituresCategoryLocalizationsRepository? _reportFundsExpendituresCategoryLocalizationsRepository;
    private IHippotherapyProgramCategoryLocalizationsRepository? _hippotherapyProgramCategoryLocalizationsRepository;
    private IHippotherapyLandingPageIntroSectionLocalizationsRepository? _hippotherapyLandingPageIntroSectionLocalizationsRepository;
    private IHippotherapyLandingPageDescriptionSectionLocalizationsRepository? _hippotherapyLandingPageDescriptionSectionLocalizationsRepository;
    private IHippotherapyLandingPageHippoventionSectionLocalizationsRepository? _hippotherapyLandingPageHippoventionSectionLocalizationsRepository;
    private IHippotherapyLandingPageAnalysisSectionLocalizationsRepository? _hippotherapyLandingPageAnalysisSectionLocalizationsRepository;
    private IHippotherapyLandingPageScientificReferencesSectionLocalizationsRepository? _hippotherapyLandingPageScientificReferencesSectionLocalizationsRepository;
    private IHippotherapyLandingPageScientificReferenceLocalizationsRepository? _hippotherapyLandingPageScientificReferenceLocalizationsRepository;
    private IHippotherapyLandingPageEthicsSectionLocalizationsRepository? _hippotherapyLandingPageEthicsSectionLocalizationsRepository;
    private IHippotherapyLandingPageEthicsPrincipleLocalizationsRepository? _hippotherapyLandingPageEthicsPrincipleLocalizationsRepository;
    private IHippotherapyLandingPageQuoteSectionLocalizationsRepository? _hippotherapyLandingPageQuoteSectionLocalizationsRepository;
    private IHippotherapyLandingPageAnotherQuoteSectionLocalizationsRepository? _hippotherapyLandingPageAnotherQuoteSectionLocalizationsRepository;
    private IHippotherapyLandingPageParticipantsSectionLocalizationsRepository? _hippotherapyLandingPageParticipantsSectionLocalizationsRepository;
    private IHippotherapyLandingPageParticipantCardLocalizationsRepository? _hippotherapyLandingPageParticipantCardLocalizationsRepository;
    private IHippotherapyLandingPageHippoventionCenterSectionLocalizationsRepository? _hippotherapyLandingPageHippoventionCenterSectionLocalizationsRepository;
    private IHippotherapyLandingPageAdvantagesSectionLocalizationsRepository? _hippotherapyLandingPageAdvantagesSectionLocalizationsRepository;
    private IHippotherapyLandingPageAdvantageCardLocalizationsRepository? _hippotherapyLandingPageAdvantageCardLocalizationsRepository;
    private IReportFundsExpendituresSettingsLocalizationsRepository? _reportFundsExpendituresSettingsLocalizationsRepository;
    private ITeamMemberLocalizationsRepository? _teamMemberLocalizationsRepository;
    private ITeamMembersRepository? _teamMembersRepository;
    private IUahBankDetailsRepository? _uahBankDetailsRepository;
    private IVisitorPagesRepository? _visitorPagesRepository;
    private IWhoWeAreContentLocalizationsRepository? _whoWeAreContentLocalizationsRepository;
    private IWhoWeAreContentsRepository? _whoWeAreContentsRepository;
    private IWhoWeAreSectionsRepository? _whoWeAreSectionsRepository;
    private IMainPageRepository? _mainPageRepository;
    private IMainAboutUsRepository? _mainAboutUsRepository;
    private IMainPartnersRepository? _mainPartnersRepository;
    private IMainDonationsRepository? _mainDonationsRepository;
    private IMainPageLocalizationsRepository? _mainPageLocalizationsRepository;
    private IMainAboutUsLocalizationsRepository? _mainAboutUsLocalizationsRepository;
    private IMainPartnersLocalizationsRepository? _mainPartnersLocalizationsRepository;
    private IMainDonationsLocalizationsRepository? _mainDonationsLocalizationsRepository;
    private IImpactStatisticsRepository? _impactStatisticsRepository;
    private IImpactStatisticsLocalizationsRepository? _impactStatisticsLocalizationsRepository;
    private IMetricRepository? _metricRepository;
    private IMetricLocalizationsRepository? _metricLocalizationsRepository;
    private IHistorySectionsRepository? _historySectionsRepository;
    private IHistorySectionContentsRepository? _historySectionContentsRepository;
    private IHistorySectionContentLocalizationsRepository? _historySectionContentLocalizationsRepository;
    private IEventNewsRepository? _eventNewsRepository;
    private IEventNewsLocalizationsRepository? _eventNewsLocalizationsRepository;
    private IEventNewsCategoryRepository? _eventNewsCategoryRepository;
    private IEventNewsCategoryLocalizationsRepository? _eventNewsCategoryLocalizationsRepository;
    private IEventsIntroSectionsRepository? _eventsIntroSectionsRepository;
    private ISectionVisibilitiesRepository? _sectionVisibilitiesRepository;
    private IEventsIntroSectionLocalizationsRepository? _eventsIntroSectionLocalizationsRepository;
    private IPublishedReportFundsExpendituresRecordsRepository? _publishedReportFundsExpendituresRecordsRepository;
    private IPublishedReportProgramExpendituresRecordsRepository? _publishedReportProgramExpendituresRecordsRepository;
    private IPublishedReportFundsExpendituresSnapshotRepository? _publishedReportFundsExpendituresSnapshotRepository;
    private IBackupReportFundsExpendituresSettingsRepository? _backupReportFundsExpendituresSettingsRepository;
    private IBackupReportFundsExpendituresSettingsLocalizationsRepository? _backupReportFundsExpendituresSettingsLocalizationsRepository;
    private IBackupReportFundsExpendituresRecordsRepository? _backupReportFundsExpendituresRecordsRepository;
    private IBackupReportProgramExpendituresRecordsRepository? _backupReportProgramExpendituresRecordsRepository;
    private IHippotherapyLandingPagesRepository? _hippotherapyLandingPagesRepository;
    private IHippotherapyLandingPageScientificReferencesRepository? _hippotherapyLandingPageScientificReferencesRepository;
    private IHippotherapyLandingPageIntroSectionsRepository? _hippotherapyLandingPageIntroSectionsRepository;
    private IHippotherapyLandingPageDescriptionSectionsRepository? _hippotherapyLandingPageDescriptionSectionsRepository;
    private IHippotherapyLandingPageHippoventionSectionsRepository? _hippotherapyLandingPageHippoventionSectionsRepository;
    private IHippotherapyLandingPageAnalysisSectionsRepository? _hippotherapyLandingPageAnalysisSectionsRepository;
    private IHippotherapyLandingPageScientificReferencesSectionsRepository? _hippotherapyLandingPageScientificReferencesSectionsRepository;
    private IHippotherapyLandingPageEthicsSectionsRepository? _hippotherapyLandingPageEthicsSectionsRepository;
    private IHippotherapyLandingPageEthicsPrinciplesRepository? _hippotherapyLandingPageEthicsPrinciplesRepository;
    private IHippotherapyLandingPageQuoteSectionsRepository? _hippotherapyLandingPageQuoteSectionsRepository;
    private IHippotherapyLandingPageAnotherQuoteSectionsRepository? _hippotherapyLandingPageAnotherQuoteSectionsRepository;
    private IHippotherapyLandingPageParticipantsSectionsRepository? _hippotherapyLandingPageParticipantsSectionsRepository;
    private IHippotherapyLandingPageParticipantCardsRepository? _hippotherapyLandingPageParticipantCardsRepository;
    private IHippotherapyLandingPageHippoventionCenterSectionsRepository? _hippotherapyLandingPageHippoventionCenterSectionsRepository;
    private IHippotherapyLandingPageAdvantagesSectionsRepository? _hippotherapyLandingPageAdvantagesSectionsRepository;
    private IHippotherapyLandingPageAdvantageCardsRepository? _hippotherapyLandingPageAdvantageCardsRepository;
    private IFeedbackReviewsRepository? _feedbackReviewsRepository;
    private IFeedbackReviewLocalizationsRepository? _feedbackReviewLocalizationsRepository;
    private IFeedbackHistoriesRepository? _feedbackHistoriesRepository;
    private IFeedbackHistoryLocalizationsRepository? _feedbackHistoryLocalizationsRepository;
    private IVideoReviewsRepository? _videoReviewsRepository;
    private IVideoReviewLocalizationsRepository? _videoReviewLocalizationsRepository;
    private IMediaCoverageItemsRepository? _mediaCoverageItemsRepository;
    private IMediaCoverageItemLocalizationsRepository? _mediaCoverageItemLocalizationsRepository;
    private IScientificPublicationsRepository? _scientificPublicationsRepository;
    private IScientificPublicationLocalizationsRepository? _scientificPublicationLocalizationsRepository;
    private IBlockTitlesRepository? _blockTitlesRepository;
    private IRefreshTokenSessionRepository? _refreshTokenSessionRepository;

    public RepositoryWrapper(VictoryCenterDbContext context)
    {
        _victoryCenterDbContext = context;
    }

    public IFaqPlacementsRepository FaqPlacementsRepository =>
        _faqPlacementsRepository ??= new FaqPlacementsRepository(_victoryCenterDbContext);

    public IFaqQuestionsRepository FaqQuestionsRepository =>
        _faqQuestionsRepository ??= new FaqQuestionsRepository(_victoryCenterDbContext);

    public ITeamCategoriesRepository TeamCategoriesRepository =>
        _categoriesRepository ??= new TeamCategoriesRepository(_victoryCenterDbContext);

    public ITeamMembersRepository TeamMembersRepository =>
        _teamMembersRepository ??= new TeamMembersRepository(_victoryCenterDbContext);

    public IVisitorPagesRepository VisitorPagesRepository =>
        _visitorPagesRepository ??= new VisitorPagesRepository(_victoryCenterDbContext);

    public IImageRepository ImageRepository => _imageRepository ??= new ImageRepository(_victoryCenterDbContext);

    public IPdfReportRepository PdfReportRepository =>
        _pdfReportRepository ??= new PdfReportRepository(_victoryCenterDbContext);

    public IPdfSectionRepository PdfSectionRepository =>
        _pdfSectionRepository ??= new PdfSectionRepository(_victoryCenterDbContext);

    public IPdfSectionLocalizationsRepository PdfSectionLocalizationsRepository =>
        _pdfSectionLocalizationsRepository ??= new PdfSectionLocalizationsRepository(_victoryCenterDbContext);

    public IHippotherapyProgramCategoriesRepository HippotherapyProgramCategoriesRepository =>
        _programCategoriesRepository
            ??= new HippotherapyProgramCategoriesRepository(_victoryCenterDbContext);

    public IHippotherapyProgramsRepository HippotherapyProgramsRepository => _hippotherapyProgramsRepository ??=
        new HippotherapyProgramsRepository(_victoryCenterDbContext);

    public ILocalizationLanguagesRepository LocalizationLanguagesRepository => _localizationLanguagesRepository
        ??= new LocalizationLanguagesRepository(_victoryCenterDbContext);

    public ITeamMemberLocalizationsRepository TeamMemberLocalizationsRepository => _teamMemberLocalizationsRepository
        ??= new TeamMemberLocalizationsRepository(_victoryCenterDbContext);

    public IUahBankDetailsRepository UahBankDetailsRepository => _uahBankDetailsRepository
        ??= new UahBankDetailsRepository(_victoryCenterDbContext);

    public IForeignBankDetailsRepository ForeignBankDetailsRepository => _foreignBankDetailsRepository
        ??= new ForeignBankDetailsRepository(_victoryCenterDbContext);

    public ICorrespondentBankDetailsRepository CorrespondentBankDetailsRepository => _correspondentBankDetailsRepository
        ??= new CorrespondentBankDetailsRepository(_victoryCenterDbContext);

    public ISupportOptionsRepository SupportOptionsRepository => _supportOptionsRepository
        ??= new SupportOptionsRepository(_victoryCenterDbContext);

    public IWhoWeAreContentsRepository WhoWeAreContentsRepository =>
        _whoWeAreContentsRepository ??= new WhoWeAreContentsRepository(_victoryCenterDbContext);

    public IWhoWeAreContentLocalizationsRepository WhoWeAreContentLocalizationsRepository =>
        _whoWeAreContentLocalizationsRepository
            ??= new WhoWeAreContentLocalizationsRepository(_victoryCenterDbContext);

    public IWhoWeAreSectionsRepository WhoWeAreSectionsRepository =>
        _whoWeAreSectionsRepository ??= new WhoWeAreSectionsRepository(_victoryCenterDbContext);

    public IFaqQuestionLocalizationsRepository FaqQuestionLocalizationsRepository => _faqQuestionLocalizationsRepository
        ??= new FaqQuestionLocalizationsRepository(_victoryCenterDbContext);

    public IPartnerRepository PartnerRepository =>
        _partnerRepository ??= new PartnerRepository(_victoryCenterDbContext);

    public IPartnerSectionsRepository PartnerSectionsRepository =>
        _partnerSectionRepository ??= new PartnerSectionsRepository(_victoryCenterDbContext);

    public IPartnersPageBannersRepository PartnersPageBannersRepository => _partnersPageBannersRepository ??=
        new PartnersPageBannersRepository(_victoryCenterDbContext);

    public IPartnersPageBannerLocalizationsRepository PartnersPageBannerLocalizationsRepository => _partnersPageBannerLocalizationsRepository ??=
        new PartnersPageBannerLocalizationsRepository(_victoryCenterDbContext);

    public IPartnerSectionLocalizationsRepository PartnerSectionLocalizationsRepository => _partnerSectionLocalizationsRepository ??=
        new PartnerSectionLocalizationsRepository(_victoryCenterDbContext);

    public IPartnerLocalizationsRepository PartnerLocalizationsRepository => _partnerLocalizationsRepository ??=
        new PartnerLocalizationsRepository(_victoryCenterDbContext);

    public ITeamCategoryLocalizationsRepository TeamCategoryLocalizationsRepository =>
        _teamCategoryLocalizationsRepository ??= new TeamCategoryLocalizationRepository(_victoryCenterDbContext);

    public IReportFundsExpendituresCategoryLocalizationsRepository ReportFundsExpendituresCategoryLocalizationsRepository =>
        _reportFundsExpendituresCategoryLocalizationsRepository ??=
            new ReportFundsExpendituresCategoryLocalizationsRepository(_victoryCenterDbContext);

    public IHippotherapyProgramCategoryLocalizationsRepository HippotherapyProgramCategoryLocalizationsRepository =>
        _hippotherapyProgramCategoryLocalizationsRepository ??=
            new HippotherapyProgramCategoryLocalizationsRepository(_victoryCenterDbContext);

    public IHippotherapyLandingPageIntroSectionLocalizationsRepository HippotherapyLandingPageIntroSectionLocalizationsRepository =>
        _hippotherapyLandingPageIntroSectionLocalizationsRepository ??=
            new HippotherapyLandingPageIntroSectionLocalizationsRepository(_victoryCenterDbContext);

    public IHippotherapyLandingPageDescriptionSectionLocalizationsRepository HippotherapyLandingPageDescriptionSectionLocalizationsRepository =>
        _hippotherapyLandingPageDescriptionSectionLocalizationsRepository ??=
            new HippotherapyLandingPageDescriptionSectionLocalizationsRepository(_victoryCenterDbContext);

    public IHippotherapyLandingPageHippoventionSectionLocalizationsRepository HippotherapyLandingPageHippoventionSectionLocalizationsRepository =>
        _hippotherapyLandingPageHippoventionSectionLocalizationsRepository ??=
            new HippotherapyLandingPageHippoventionSectionLocalizationsRepository(_victoryCenterDbContext);

    public IHippotherapyLandingPageAnalysisSectionLocalizationsRepository HippotherapyLandingPageAnalysisSectionLocalizationsRepository =>
        _hippotherapyLandingPageAnalysisSectionLocalizationsRepository ??=
            new HippotherapyLandingPageAnalysisSectionLocalizationsRepository(_victoryCenterDbContext);

    public IHippotherapyLandingPageScientificReferencesSectionLocalizationsRepository HippotherapyLandingPageScientificReferencesSectionLocalizationsRepository =>
        _hippotherapyLandingPageScientificReferencesSectionLocalizationsRepository ??=
            new HippotherapyLandingPageScientificReferencesSectionLocalizationsRepository(_victoryCenterDbContext);

    public IHippotherapyLandingPageScientificReferenceLocalizationsRepository HippotherapyLandingPageScientificReferenceLocalizationsRepository =>
        _hippotherapyLandingPageScientificReferenceLocalizationsRepository ??=
            new HippotherapyLandingPageScientificReferenceLocalizationsRepository(_victoryCenterDbContext);

    public IHippotherapyLandingPageEthicsSectionLocalizationsRepository HippotherapyLandingPageEthicsSectionLocalizationsRepository =>
        _hippotherapyLandingPageEthicsSectionLocalizationsRepository ??=
            new HippotherapyLandingPageEthicsSectionLocalizationsRepository(_victoryCenterDbContext);

    public IHippotherapyLandingPageEthicsPrincipleLocalizationsRepository HippotherapyLandingPageEthicsPrincipleLocalizationsRepository =>
        _hippotherapyLandingPageEthicsPrincipleLocalizationsRepository ??=
            new HippotherapyLandingPageEthicsPrincipleLocalizationsRepository(_victoryCenterDbContext);

    public IHippotherapyLandingPageQuoteSectionLocalizationsRepository HippotherapyLandingPageQuoteSectionLocalizationsRepository =>
        _hippotherapyLandingPageQuoteSectionLocalizationsRepository ??=
            new HippotherapyLandingPageQuoteSectionLocalizationsRepository(_victoryCenterDbContext);

    public IHippotherapyLandingPageAnotherQuoteSectionLocalizationsRepository HippotherapyLandingPageAnotherQuoteSectionLocalizationsRepository =>
        _hippotherapyLandingPageAnotherQuoteSectionLocalizationsRepository ??=
            new HippotherapyLandingPageAnotherQuoteSectionLocalizationsRepository(_victoryCenterDbContext);

    public IHippotherapyLandingPageParticipantsSectionLocalizationsRepository HippotherapyLandingPageParticipantsSectionLocalizationsRepository =>
        _hippotherapyLandingPageParticipantsSectionLocalizationsRepository ??=
            new HippotherapyLandingPageParticipantsSectionLocalizationsRepository(_victoryCenterDbContext);

    public IHippotherapyLandingPageParticipantCardLocalizationsRepository HippotherapyLandingPageParticipantCardLocalizationsRepository =>
        _hippotherapyLandingPageParticipantCardLocalizationsRepository ??=
            new HippotherapyLandingPageParticipantCardLocalizationsRepository(_victoryCenterDbContext);

    public IHippotherapyLandingPageHippoventionCenterSectionLocalizationsRepository HippotherapyLandingPageHippoventionCenterSectionLocalizationsRepository =>
        _hippotherapyLandingPageHippoventionCenterSectionLocalizationsRepository ??=
            new HippotherapyLandingPageHippoventionCenterSectionLocalizationsRepository(_victoryCenterDbContext);

    public IHippotherapyLandingPageAdvantagesSectionLocalizationsRepository HippotherapyLandingPageAdvantagesSectionLocalizationsRepository =>
        _hippotherapyLandingPageAdvantagesSectionLocalizationsRepository ??=
            new HippotherapyLandingPageAdvantagesSectionLocalizationsRepository(_victoryCenterDbContext);

    public IHippotherapyLandingPageAdvantageCardLocalizationsRepository HippotherapyLandingPageAdvantageCardLocalizationsRepository =>
        _hippotherapyLandingPageAdvantageCardLocalizationsRepository ??=
            new HippotherapyLandingPageAdvantageCardLocalizationsRepository(_victoryCenterDbContext);

    public IReportFundsExpendituresSettingsLocalizationsRepository ReportFundsExpendituresSettingsLocalizationsRepository =>
        _reportFundsExpendituresSettingsLocalizationsRepository ??=
            new ReportFundsExpendituresSettingsLocalizationsRepository(_victoryCenterDbContext);

    public IProgramSectionContentsRepository ProgramSectionContentsRepository => _programSectionContentsRepository ??=
        new ProgramSectionContentsRepository(_victoryCenterDbContext);

    public IProgramSectionContentLocalizationsRepository ProgramSectionContentLocalizationsRepository =>
        _programSectionContentLocalizationsRepository ??=
            new ProgramSectionContentLocalizationsRepository(_victoryCenterDbContext);

    public IHippotherapyProgramsLocalizationsRepository HippotherapyProgramsLocalizationsRepository =>
        _programsLocalizationsRepository
            ??= new HippotherapyProgramsLocalizationsRepository(_victoryCenterDbContext);

    public ICollectedFundsBlockRepository CollectedFundsBlockRepository => _collectedFundsBlockRepository ??=
        new CollectedFundsBlockRepository(_victoryCenterDbContext);

    public IReportProgramOutcomesRepository ReportProgramOutcomesRepository => _reportProgramOutcomesRepository ??=
        new ReportProgramOutcomesRepository(_victoryCenterDbContext);

    public IChangedLivesBlockRepository ChangedLivesBlockRepository => _changedLivesBlockRepository ??=
        new ChangedLivesBlockRepository(_victoryCenterDbContext);

    public IReportFundsExpendituresCategoriesRepository ReportFundsExpendituresCategoriesRepository =>
        _reportFundsExpendituresCategoriesRepository ??=
            new ReportFundsExpendituresCategoriesRepository(_victoryCenterDbContext);

    public IReportFundsExpendituresRecordsRepository ReportFundsExpendituresRecordsRepository =>
        _reportFundsExpendituresRecordsRepository ??=
            new ReportFundsExpendituresRecordsRepository(_victoryCenterDbContext);

    public IReportFundsExpendituresSettingsRepository ReportFundsExpendituresSettingsRepository =>
        _reportFundsExpendituresSettingsRepository ??=
            new ReportFundsExpendituresSettingsRepository(_victoryCenterDbContext);

    public IReportProgramExpendituresRecordsRepository ReportProgramExpendituresRecordsRepository =>
        _reportProgramExpendituresRecordsRepository ??=
            new ReportProgramExpendituresRecordsRepository(_victoryCenterDbContext);

    public ICompanyProfileRepository CompanyProfileRepository =>
        _companyProfileRepository ??= new CompanyProfileRepository(_victoryCenterDbContext);

    public ICompanyProfileContactRepository CompanyProfileContactRepository =>
        _companyProfileContactRepository ??= new CompanyProfileContactRepository(_victoryCenterDbContext);

    public ICompanyProfileRequisiteRepository CompanyProfileRequisiteRepository =>
        _companyProfileRequisiteRepository ??= new CompanyProfileRequisiteRepository(_victoryCenterDbContext);

    public ICompanyProfileContactLocalizationsRepository CompanyProfileContactLocalizationsRepository =>
        _companyProfileContactLocalizationsRepository ??=
            new CompanyProfileContactLocalizationsRepository(_victoryCenterDbContext);

    public ICompanyProfileRequisiteLocalizationsRepository CompanyProfileRequisiteLocalizationsRepository =>
        _companyProfileRequisiteLocalizationsRepository ??=
            new CompanyProfileRequisiteLocalizationsRepository(_victoryCenterDbContext);

    public IMainPageRepository MainPageRepository =>
        _mainPageRepository ??= new MainPageRepository(_victoryCenterDbContext);

    public IMainAboutUsRepository MainAboutUsRepository =>
        _mainAboutUsRepository ??= new MainAboutUsRepository(_victoryCenterDbContext);

    public IMainPartnersRepository MainPartnersRepository =>
        _mainPartnersRepository ??= new MainPartnersRepository(_victoryCenterDbContext);

    public IMainDonationsRepository MainDonationsRepository =>
        _mainDonationsRepository ??= new MainDonationsRepository(_victoryCenterDbContext);

    public IMainPageLocalizationsRepository MainPageLocalizationsRepository =>
        _mainPageLocalizationsRepository ??= new MainPageLocalizationsRepository(_victoryCenterDbContext);

    public IMainAboutUsLocalizationsRepository MainAboutUsLocalizationsRepository =>
        _mainAboutUsLocalizationsRepository ??= new MainAboutUsLocalizationsRepository(_victoryCenterDbContext);

    public IMainPartnersLocalizationsRepository MainPartnersLocalizationsRepository =>
        _mainPartnersLocalizationsRepository ??= new MainPartnersLocalizationsRepository(_victoryCenterDbContext);

    public IMainDonationsLocalizationsRepository MainDonationsLocalizationsRepository =>
        _mainDonationsLocalizationsRepository ??= new MainDonationsLocalizationsRepository(_victoryCenterDbContext);

    public IImpactStatisticsRepository ImpactStatisticsRepository =>
        _impactStatisticsRepository ??= new ImpactStatisticsRepository(_victoryCenterDbContext);

    public IImpactStatisticsLocalizationsRepository ImpactStatisticsLocalizationsRepository =>
        _impactStatisticsLocalizationsRepository ??= new ImpactStatisticsLocalizationsRepository(_victoryCenterDbContext);

    public IMetricRepository MetricRepository =>
        _metricRepository ??= new MetricRepository(_victoryCenterDbContext);

    public IMetricLocalizationsRepository MetricLocalizationsRepository =>
        _metricLocalizationsRepository ??= new MetricLocalizationsRepository(_victoryCenterDbContext);

    public IHistorySectionsRepository HistorySectionsRepository =>
        _historySectionsRepository ??= new HistorySectionsRepository(_victoryCenterDbContext);
    public IHistorySectionContentsRepository HistorySectionContentsRepository =>
        _historySectionContentsRepository ??= new HistorySectionContentsRepository(_victoryCenterDbContext);

    public IHistorySectionContentLocalizationsRepository HistorySectionContentLocalizationsRepository =>
        _historySectionContentLocalizationsRepository ??= new HistorySectionContentLocalizationsRepository(_victoryCenterDbContext);

    public IEventNewsRepository EventNewsRepository =>
        _eventNewsRepository ??= new EventNewsRepository(_victoryCenterDbContext);

    public IEventNewsLocalizationsRepository EventNewsLocalizationsRepository =>
        _eventNewsLocalizationsRepository ??= new EventNewsLocalizationsRepository(_victoryCenterDbContext);

    public IEventNewsCategoryRepository EventNewsCategoryRepository =>
        _eventNewsCategoryRepository ??= new EventNewsCategoryRepository(_victoryCenterDbContext);

    public IEventNewsCategoryLocalizationsRepository EventNewsCategoryLocalizationsRepository =>
        _eventNewsCategoryLocalizationsRepository ??=
            new EventNewsCategoryLocalizationsRepository(_victoryCenterDbContext);

    public IEventsIntroSectionsRepository EventsIntroSectionsRepository =>
        _eventsIntroSectionsRepository ??= new EventsIntroSectionsRepository(_victoryCenterDbContext);

    public IEventsIntroSectionLocalizationsRepository EventsIntroSectionLocalizationsRepository =>
        _eventsIntroSectionLocalizationsRepository ??=
            new EventsIntroSectionLocalizationsRepository(_victoryCenterDbContext);

    public ISectionVisibilitiesRepository SectionVisibilitiesRepository =>
        _sectionVisibilitiesRepository ??= new SectionVisibilitiesRepository(_victoryCenterDbContext);

    public IPublishedReportFundsExpendituresRecordsRepository PublishedReportFundsExpendituresRecordsRepository =>
        _publishedReportFundsExpendituresRecordsRepository ??=
            new PublishedReportFundsExpendituresRecordsRepository(_victoryCenterDbContext);

    public IPublishedReportProgramExpendituresRecordsRepository PublishedReportProgramExpendituresRecordsRepository =>
        _publishedReportProgramExpendituresRecordsRepository ??=
            new PublishedReportProgramExpendituresRecordsRepository(_victoryCenterDbContext);

    public IPublishedReportFundsExpendituresSnapshotRepository PublishedReportFundsExpendituresSnapshotRepository =>
        _publishedReportFundsExpendituresSnapshotRepository ??=
            new PublishedReportFundsExpendituresSnapshotRepository(_victoryCenterDbContext);

    public IBackupReportFundsExpendituresSettingsRepository BackupReportFundsExpendituresSettingsRepository =>
        _backupReportFundsExpendituresSettingsRepository ??=
            new BackupReportFundsExpendituresSettingsRepository(_victoryCenterDbContext);

    public IBackupReportFundsExpendituresSettingsLocalizationsRepository BackupReportFundsExpendituresSettingsLocalizationsRepository =>
        _backupReportFundsExpendituresSettingsLocalizationsRepository ??=
            new BackupReportFundsExpendituresSettingsLocalizationsRepository(_victoryCenterDbContext);

    public IBackupReportFundsExpendituresRecordsRepository BackupReportFundsExpendituresRecordsRepository =>
        _backupReportFundsExpendituresRecordsRepository ??=
            new BackupReportFundsExpendituresRecordsRepository(_victoryCenterDbContext);

    public IBackupReportProgramExpendituresRecordsRepository BackupReportProgramExpendituresRecordsRepository =>
        _backupReportProgramExpendituresRecordsRepository ??=
            new BackupReportProgramExpendituresRecordsRepository(_victoryCenterDbContext);

    public IHippotherapyLandingPagesRepository HippotherapyLandingPagesRepository =>
        _hippotherapyLandingPagesRepository ??= new HippotherapyLandingPagesRepository(_victoryCenterDbContext);

    public IHippotherapyLandingPageScientificReferencesRepository HippotherapyLandingPageScientificReferencesRepository =>
        _hippotherapyLandingPageScientificReferencesRepository ??= new HippotherapyLandingPageScientificReferencesRepository(_victoryCenterDbContext);

    public IHippotherapyLandingPageIntroSectionsRepository HippotherapyLandingPageIntroSectionsRepository =>
        _hippotherapyLandingPageIntroSectionsRepository ??= new HippotherapyLandingPageIntroSectionsRepository(_victoryCenterDbContext);

    public IHippotherapyLandingPageDescriptionSectionsRepository HippotherapyLandingPageDescriptionSectionsRepository =>
        _hippotherapyLandingPageDescriptionSectionsRepository ??= new HippotherapyLandingPageDescriptionSectionsRepository(_victoryCenterDbContext);

    public IHippotherapyLandingPageHippoventionSectionsRepository HippotherapyLandingPageHippoventionSectionsRepository =>
        _hippotherapyLandingPageHippoventionSectionsRepository ??= new HippotherapyLandingPageHippoventionSectionsRepository(_victoryCenterDbContext);

    public IHippotherapyLandingPageAnalysisSectionsRepository HippotherapyLandingPageAnalysisSectionsRepository =>
        _hippotherapyLandingPageAnalysisSectionsRepository ??= new HippotherapyLandingPageAnalysisSectionsRepository(_victoryCenterDbContext);

    public IHippotherapyLandingPageScientificReferencesSectionsRepository HippotherapyLandingPageScientificReferencesSectionsRepository =>
        _hippotherapyLandingPageScientificReferencesSectionsRepository ??= new HippotherapyLandingPageScientificReferencesSectionsRepository(_victoryCenterDbContext);

    public IHippotherapyLandingPageEthicsSectionsRepository HippotherapyLandingPageEthicsSectionsRepository =>
        _hippotherapyLandingPageEthicsSectionsRepository ??= new HippotherapyLandingPageEthicsSectionsRepository(_victoryCenterDbContext);

    public IHippotherapyLandingPageEthicsPrinciplesRepository HippotherapyLandingPageEthicsPrinciplesRepository =>
        _hippotherapyLandingPageEthicsPrinciplesRepository ??= new HippotherapyLandingPageEthicsPrinciplesRepository(_victoryCenterDbContext);

    public IHippotherapyLandingPageQuoteSectionsRepository HippotherapyLandingPageQuoteSectionsRepository =>
        _hippotherapyLandingPageQuoteSectionsRepository ??= new HippotherapyLandingPageQuoteSectionsRepository(_victoryCenterDbContext);

    public IHippotherapyLandingPageAnotherQuoteSectionsRepository HippotherapyLandingPageAnotherQuoteSectionsRepository =>
        _hippotherapyLandingPageAnotherQuoteSectionsRepository ??= new HippotherapyLandingPageAnotherQuoteSectionsRepository(_victoryCenterDbContext);

    public IHippotherapyLandingPageParticipantsSectionsRepository HippotherapyLandingPageParticipantsSectionsRepository =>
        _hippotherapyLandingPageParticipantsSectionsRepository ??= new HippotherapyLandingPageParticipantsSectionsRepository(_victoryCenterDbContext);

    public IHippotherapyLandingPageParticipantCardsRepository HippotherapyLandingPageParticipantCardsRepository =>
        _hippotherapyLandingPageParticipantCardsRepository ??= new HippotherapyLandingPageParticipantCardsRepository(_victoryCenterDbContext);

    public IHippotherapyLandingPageHippoventionCenterSectionsRepository HippotherapyLandingPageHippoventionCenterSectionsRepository =>
        _hippotherapyLandingPageHippoventionCenterSectionsRepository ??= new HippotherapyLandingPageHippoventionCenterSectionsRepository(_victoryCenterDbContext);

    public IHippotherapyLandingPageAdvantagesSectionsRepository HippotherapyLandingPageAdvantagesSectionsRepository =>
        _hippotherapyLandingPageAdvantagesSectionsRepository ??= new HippotherapyLandingPageAdvantagesSectionsRepository(_victoryCenterDbContext);

    public IHippotherapyLandingPageAdvantageCardsRepository HippotherapyLandingPageAdvantageCardsRepository =>
        _hippotherapyLandingPageAdvantageCardsRepository ??= new HippotherapyLandingPageAdvantageCardsRepository(_victoryCenterDbContext);

    public IFeedbackHistoriesRepository FeedbackHistoriesRepository =>
        _feedbackHistoriesRepository ??= new FeedbackHistoriesRepository(_victoryCenterDbContext);

    public IFeedbackHistoryLocalizationsRepository FeedbackHistoryLocalizationsRepository =>
        _feedbackHistoryLocalizationsRepository ??=
            new FeedbackHistoryLocalizationsRepository(_victoryCenterDbContext);

    public IMediaCoverageItemsRepository MediaCoverageItemsRepository =>
        _mediaCoverageItemsRepository ??= new MediaCoverageItemsRepository(_victoryCenterDbContext);

    public IMediaCoverageItemLocalizationsRepository MediaCoverageItemLocalizationsRepository =>
        _mediaCoverageItemLocalizationsRepository ??=
            new MediaCoverageItemLocalizationsRepository(_victoryCenterDbContext);

    public IScientificPublicationsRepository ScientificPublicationsRepository =>
        _scientificPublicationsRepository ??= new ScientificPublicationsRepository(_victoryCenterDbContext);

    public IScientificPublicationLocalizationsRepository ScientificPublicationLocalizationsRepository =>
        _scientificPublicationLocalizationsRepository ??=
            new ScientificPublicationLocalizationsRepository(_victoryCenterDbContext);

    public IBlockTitlesRepository BlockTitlesRepository =>
        _blockTitlesRepository ??= new BlockTitlesRepository(_victoryCenterDbContext);

    public IFeedbackReviewsRepository FeedbackReviewsRepository =>
        _feedbackReviewsRepository ??= new FeedbackReviewsRepository(_victoryCenterDbContext);

    public IFeedbackReviewLocalizationsRepository FeedbackReviewLocalizationsRepository =>
        _feedbackReviewLocalizationsRepository ??=
            new FeedbackReviewLocalizationsRepository(_victoryCenterDbContext);

    public IVideoReviewsRepository VideoReviewsRepository =>
        _videoReviewsRepository ??= new VideoReviewsRepository(_victoryCenterDbContext);

    public IVideoReviewLocalizationsRepository VideoReviewLocalizationsRepository =>
        _videoReviewLocalizationsRepository ??=
            new VideoReviewLocalizationsRepository(_victoryCenterDbContext);

    public IRefreshTokenSessionRepository RefreshTokenSessionRepository =>
        _refreshTokenSessionRepository ??=
            new RefreshTokenSessionRepository(_victoryCenterDbContext);

    public void AddAuditLog(AuditLog auditLog)
    {
        _victoryCenterDbContext.AuditLogs.Add(auditLog);
    }

    public int SaveChanges()
    {
        return _victoryCenterDbContext.SaveChanges();
    }

    public async Task<int> SaveChangesAsync()
    {
        return await _victoryCenterDbContext.SaveChangesAsync();
    }

    public Task ReloadAsync<TEntity>(TEntity entity, CancellationToken cancellationToken = default)
        where TEntity : class
    {
        return _victoryCenterDbContext.Entry(entity).ReloadAsync(cancellationToken);
    }

    public Task<IDbContextTransaction> BeginTransactionAsync(CancellationToken cancellationToken = default)
    {
        return _victoryCenterDbContext.Database.BeginTransactionAsync(cancellationToken);
    }

    public Task<IDbContextTransaction> BeginTransactionAsync(
        System.Data.IsolationLevel isolationLevel,
        CancellationToken cancellationToken)
    {
        var database = _victoryCenterDbContext.Database;
        return database.IsRelational()
            ? database.BeginTransactionAsync(isolationLevel, cancellationToken)
            : BeginTransactionAsync(cancellationToken);
    }

    public IRepositoryBase<TEntity> GetRepository<TEntity>()
        where TEntity : class
    {
        var properties = GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance);

        foreach (var property in properties)
        {
            var propertyValue = property.GetValue(this);

            if (propertyValue is IRepositoryBase<TEntity> matchingRepository)
            {
                return matchingRepository;
            }
        }

        throw new NotImplementedException(
            $"Repository for entity type '{typeof(TEntity).Name}' is not found in {nameof(RepositoryWrapper)}.");
    }
}

using System.Reflection;
using FluentValidation;
using Microsoft.AspNetCore.CookiePolicy;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;
using Resend;
using Slugify;
using VictoryCenter.BLL;
using VictoryCenter.BLL.Behaviors;
using VictoryCenter.BLL.Commands.Public.Payment.Common;
using VictoryCenter.BLL.Constants;
using VictoryCenter.BLL.Helpers;
using VictoryCenter.BLL.Interceptors;
using VictoryCenter.BLL.Interfaces.Audit;
using VictoryCenter.BLL.Interfaces.BlobStorage;
using VictoryCenter.BLL.Interfaces.Captcha;
using VictoryCenter.BLL.Interfaces.Concurrency;
using VictoryCenter.BLL.Interfaces.Email;
using VictoryCenter.BLL.Interfaces.HippotherapyLandingPages;
using VictoryCenter.BLL.Interfaces.HippotherapyPrograms;
using VictoryCenter.BLL.Interfaces.HtmlSanitization;
using VictoryCenter.BLL.Interfaces.ImageValidation;
using VictoryCenter.BLL.Interfaces.Localization;
using VictoryCenter.BLL.Interfaces.MainPage;
using VictoryCenter.BLL.Interfaces.Partners;
using VictoryCenter.BLL.Interfaces.PaymentService;
using VictoryCenter.BLL.Interfaces.PdfReports;
using VictoryCenter.BLL.Interfaces.PdfStorage;
using VictoryCenter.BLL.Interfaces.ReorderService;
using VictoryCenter.BLL.Interfaces.ReportFundsExpendituresRecordHelper;
using VictoryCenter.BLL.Interfaces.Search;
using VictoryCenter.BLL.Interfaces.SlugService;
using VictoryCenter.BLL.Interfaces.WhoWeAreContentFactory;
using VictoryCenter.BLL.Options;
using VictoryCenter.BLL.Options.Captcha;
using VictoryCenter.BLL.Options.Email;
using VictoryCenter.BLL.Options.Email.EmailOptions;
using VictoryCenter.BLL.Options.Payment;
using VictoryCenter.BLL.Services.Audit;
using VictoryCenter.BLL.Services.BlobStorage;
using VictoryCenter.BLL.Services.Captcha;
using VictoryCenter.BLL.Services.Concurrency;
using VictoryCenter.BLL.Services.Email;
using VictoryCenter.BLL.Services.FundsMetricSync;
using VictoryCenter.BLL.Services.HippotherapyLandingPages;
using VictoryCenter.BLL.Services.HippotherapyPrograms;
using VictoryCenter.BLL.Services.HtmlSanitization;
using VictoryCenter.BLL.Services.ImageValidation;
using VictoryCenter.BLL.Services.Localization;
using VictoryCenter.BLL.Services.MainPage;
using VictoryCenter.BLL.Services.Partners;
using VictoryCenter.BLL.Services.PaymentService;
using VictoryCenter.BLL.Services.PdfReports;
using VictoryCenter.BLL.Services.PdfStorage;
using VictoryCenter.BLL.Services.ReorderService;
using VictoryCenter.BLL.Services.Search;
using VictoryCenter.BLL.Services.SlugService;
using VictoryCenter.BLL.Services.StorageLifecycle;
using VictoryCenter.BLL.Services.WhoWeAreContentFactory;
using VictoryCenter.DAL.Data;
using VictoryCenter.DAL.Entities;
using VictoryCenter.DAL.Entities.HippotherapyLandingPageContents;
using VictoryCenter.DAL.Entities.Localization;
using VictoryCenter.DAL.Entities.WhoWeAreContents;
using VictoryCenter.DAL.Enums;
using VictoryCenter.DAL.Repositories.Interfaces.Base;
using VictoryCenter.DAL.Repositories.Realizations.Base;
using VictoryCenter.WebAPI.Factories;
using VictoryCenter.WebAPI.Filters;
using VictoryCenter.WebAPI.HealthChecks;
using VictoryCenter.WebAPI.Middleware;
using VictoryCenter.WebAPI.Services;
using VictoryCenter.WebAPI.Services.Concurrency;
using VictoryCenter.WebAPI.Utils;
using MainPageEntity = VictoryCenter.DAL.Entities.MainPage;

namespace VictoryCenter.WebAPI.Extensions;

public static class ServicesConfiguration
{
    private const string LocalStorageProvider = "Local";
    private const string AzureStorageProvider = "Azure";

    private static readonly (string Name, MetricKind Kind, LegacyMetricType LegacyType)[] DefaultMetrics =
    [
        ("Партнерів", MetricKind.Standard, LegacyMetricType.Partners),
        ("Програм", MetricKind.Standard, LegacyMetricType.Programs),
        ("Зібрано", MetricKind.RaisedFunds, LegacyMetricType.Raised),
        ("Годин терапії", MetricKind.Standard, LegacyMetricType.TherapyHours),
    ];

    public static void AddApplicationServices(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<StorageLifecycleOptions>()
            .Bind(configuration.GetSection(StorageLifecycleConstants.SectionName))
            .ValidateDataAnnotations()
            .Validate(
                options => options.RetryDelaySeconds <= options.MaxRetryDelaySeconds,
                StorageLifecycleConstants.InvalidRetryDelay)
            .ValidateOnStart();
        services.AddScoped<LocalStorageFiles>();
        services.AddScoped<StorageUploadReservations>();
        services.AddScoped<StorageOperationProcessor>();
        services.AddScoped<StorageReconciliation>();
        services.AddHostedService<StorageOperationWorker>();
        services.AddHostedService<StorageReconciliationWorker>();

        var connectionString = configuration.GetConnectionString("DefaultConnection");

        services.AddSingleton<IRichTextSanitizer, RichTextSanitizer>();
        services.AddSingleton<RichTextSanitizationInterceptor>();
        services.AddSingleton<IAuditLogFactory, AuditLogFactory>();
        services.AddSingleton<AuditInterceptor>();

        services.AddDbContext<VictoryCenterDbContext>((serviceProvider, options) =>
        {
            options.UseSqlServer(connectionString, opt =>
            {
                opt.MigrationsAssembly(typeof(VictoryCenterDbContext).Assembly.GetName().Name);
                opt.MigrationsHistoryTable("__EFMigrationsHistory", schema: "entity_framework");
            });
            options.AddInterceptors(
                serviceProvider.GetRequiredService<RichTextSanitizationInterceptor>(),
                serviceProvider.GetRequiredService<AuditInterceptor>());
        });

        services.AddAdminAuthentication(configuration);

        services.Configure<CookiePolicyOptions>(options =>
        {
            options.MinimumSameSitePolicy = SameSiteMode.Strict;
            options.Secure = CookieSecurePolicy.Always;
            options.HttpOnly = HttpOnlyPolicy.Always;
        });

        var corsSettings = SettingsExtractor.GetCorsSettings(configuration);

        string[] exposedHeaders = [.. corsSettings.ExposedHeaders, Microsoft.Net.Http.Headers.HeaderNames.RetryAfter];
        services.AddCors(opt =>
        {
            opt.AddDefaultPolicy(policy =>
            {
                policy.WithOrigins(corsSettings.AllowedOrigins)
                    .WithHeaders(corsSettings.AllowedHeaders)
                    .WithMethods(corsSettings.AllowedMethods)
                    .WithExposedHeaders(exposedHeaders)
                    .AllowCredentials()
                    .SetPreflightMaxAge(TimeSpan.FromSeconds(corsSettings.PreflightMaxAge));
            });
        });

        ValidatorOptions.Global.DefaultRuleLevelCascadeMode = CascadeMode.Stop;
    }

    public static void AddCustomServices(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddControllers();
        services.AddApiExceptionHandling();
        services.AddOpenApi();
        services.AddAutoMapper(typeof(BllAssemblyMarker).Assembly);

        services.AddMediatR(cfg =>
        {
            cfg.RegisterServicesFromAssembly(typeof(BllAssemblyMarker).Assembly);

            cfg.AddBehaviors();
        });

        services.AddValidatorsFromAssemblyContaining<BllAssemblyMarker>();

        ValidatorOptions.Global.DefaultRuleLevelCascadeMode = CascadeMode.Stop;
        ValidatorOptions.Global.DefaultClassLevelCascadeMode = CascadeMode.Continue;

        services.AddScoped<IWhoWeAreContentFactory, WhoWeAreContentFactory>();
        services.AddScoped<IRepositoryWrapper, RepositoryWrapper>();
        services.AddScoped<IRaisedFundsMetricSyncService, RaisedFundsMetricSyncService>();
        services.AddSingleton<ProblemDetailsFactory, CustomProblemDetailsFactory>();
        services.AddScoped<StrictJsonValidationFilter>();
        services.ConfigureBlob(configuration);
        services.ConfigurePdf(configuration);
        services.ConfigureEmail(configuration);

        services.AddOptions<WayForPayOptions>()
            .BindConfiguration(WayForPayOptions.Position)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddOptions<ContactUsEmailOptions>()
            .BindConfiguration(ContactUsEmailOptions.Position)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddOptions<EmailOptions>()
            .BindConfiguration(EmailOptions.Position)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddOptions<CloudflareTurnstileCaptchaOptions>()
            .BindConfiguration(CloudflareTurnstileCaptchaOptions.Position)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddOptions<LogRedactionOptions>()
            .BindConfiguration(LogRedactionOptions.SectionName);
        services.AddSingleton<IRequestLogSanitizer, RequestLogSanitizer>();

        services.AddHttpClient("Way4PayClient")
            .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
            {
                AllowAutoRedirect = false
            });

        services.AddSingleton<TimeProvider>(TimeProvider.System);
        services.AddOptions<ContentLockOptions>()
            .BindConfiguration(ContentLockOptions.Position)
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddSingleton<IContentLockManager, InMemoryContentLockManager>();
        services.AddSingleton<IContentLockResourcePolicy, ContentLockResourcePolicy>();
        services.AddScoped<IContentLockUpdateCompletionService, ContentLockUpdateCompletionService>();
        services.AddSingleton<IContentLockNotifier, SignalRContentLockNotifier>();
        services.AddHostedService<ContentLockExpirationService>();
        services.AddSingleton<IImageContentValidator, ImageContentValidator>();
        services.AddSingleton<ISlugHelper>(new SlugHelperForNonAsciiLanguages(new SlugHelperConfiguration
        {
            MaximumLength = 200,
        }));
        services.AddScoped<ISlugService, SlugService>();

        services.AddScoped<IPaymentService, PaymentService>();

        services.AddScoped<IReorderService, ReorderService>();
        services.AddScoped<IMetricVisibilityService, MetricVisibilityService>();

        services.AddScoped(typeof(ISearchService<>), typeof(SearchService<>));

        services.AddScoped(typeof(ILocalizationService<,>), typeof(LocalizationService<,>));
        services.AddScoped<IMainPageBlocksLocalizationUpdater, MainPageBlocksLocalizationUpdater>();
        services.AddScoped<IPartnerSectionLocalizationUpdater, PartnerSectionLocalizationUpdater>();
        services.AddScoped<IHippotherapyLandingPageLocalizationBuilder, HippotherapyLandingPageLocalizationBuilder>();
        services.AddScoped<IHippotherapyLandingPageResponseFactory, HippotherapyLandingPageResponseFactory>();
        services.AddScoped<IHippotherapyLandingPageAdvantageCardLocalizationUpdater, HippotherapyLandingPageAdvantageCardLocalizationUpdater>();
        services.AddScoped<IHippotherapyLandingPageParticipantCardLocalizationUpdater, HippotherapyLandingPageParticipantCardLocalizationUpdater>();
        services.AddScoped<IHippotherapyLandingPageScientificReferenceLocalizationUpdater, HippotherapyLandingPageScientificReferenceLocalizationUpdater>();
        services.AddScoped<IHippotherapyLandingPageEthicsPrincipleLocalizationUpdater, HippotherapyLandingPageEthicsPrincipleLocalizationUpdater>();

        services.AddScoped<IProgramSectionContentService, ProgramSectionContentService>();
        services.AddScoped<IProgramSectionContentLocalizationTracker, ProgramSectionContentLocalizationTracker>();

        services.AddScoped<IReportFundsExpendituresRecordHelper, ReportFundsExpendituresRecordHelper>();

        services.AddHttpClient<ICaptchaResponseTokenValidationService, CloudflareTurnstileCaptchaResponseTokenValidationService>(
                client => client.Timeout = Timeout.InfiniteTimeSpan)
            .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });

        services.ScanInterfacesAndRegisterImplementations(typeof(BllAssemblyMarker).Assembly, typeof(IPaymentFactory), ServiceLifetime.Scoped);
        services.ScanInterfacesAndRegisterImplementations(typeof(BllAssemblyMarker).Assembly, typeof(IPaymentCommandHandler<,>), ServiceLifetime.Scoped);

        services.AddSignalR();
        services.AddMemoryCache();
        services.AddSingleton<IPdfTicketStore, MemoryCachePdfTicketStore>();
        services.AddHealthChecks()
            .AddCheck<SqlDatabaseHealthCheck>("sql", tags: ["ready"]);
    }

    public static void MapOpenApi(this IApplicationBuilder app)
    {
        var env = app.ApplicationServices.GetRequiredService<IWebHostEnvironment>();

        if (!env.IsDevelopment())
        {
            app.UseMiddleware<SwaggerBasicAuthMiddleware>();
        }

        app.UseSwagger();
        app.UseSwaggerUI(c =>
        {
            c.SwaggerEndpoint("/swagger/v1/swagger.json", "VictoryCenter API V1");
            c.RoutePrefix = "swagger";
        });
    }

    public static async Task ApplyMigrationsAsync(this WebApplication app)
    {
        var logger = app.Services.GetRequiredService<ILogger<Program>>();
        try
        {
            using IServiceScope localScope = app.Services.CreateScope();
            var victoryCenterDbContext = localScope.ServiceProvider.GetRequiredService<VictoryCenterDbContext>();

            // Integration tests use EF Core InMemory, which does not support relational migration operations.
            if (!victoryCenterDbContext.Database.IsRelational())
            {
                logger.LogInformation(
                    "Skipping startup migrations for non-relational database provider {DatabaseProvider}",
                    victoryCenterDbContext.Database.ProviderName);
                return;
            }

            var pendingMigrations = await victoryCenterDbContext.Database.GetPendingMigrationsAsync();
            var migrations = pendingMigrations.ToList();

            if (migrations.Any())
            {
                logger.LogInformation("Pending migrations: {PendingMigrations}", string.Join(", ", migrations));
                var appliedMigrationsBefore = await victoryCenterDbContext.Database.GetAppliedMigrationsAsync();

                await victoryCenterDbContext.Database.MigrateAsync();

                logger.LogInformation("Migrations applied successfully.");
                var appliedMigrationsAfter = await victoryCenterDbContext.Database.GetAppliedMigrationsAsync();
                var newlyAppliedMigrations = appliedMigrationsAfter.Except(appliedMigrationsBefore);
                var appliedMigrations = newlyAppliedMigrations.ToList();

                if (appliedMigrations.Any())
                {
                    logger.LogInformation("Newly applied migrations: {NewlyAppliedMigrations}", string.Join(", ", appliedMigrations));
                }
                else
                {
                    logger.LogInformation("No new migrations were applied.");
                }
            }
            else
            {
                logger.LogInformation("No pending migrations.");
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "An error occurred during startup migration");

            // Do not serve traffic when the application model is newer than the database schema.
            throw;
        }
    }

    public static async Task CreateInitialDataAsync(this IServiceProvider services)
    {
        await services.CreateInitialAdminAsync();
        await services.SeedVisitorPagesAsync();
        await services.CreateInitialLocalizationLanguages();
        await services.CreateInitialWhoWeArePages();
        await services.CreateInitialPdfSection();
        await services.CreateInitialPartnersPageBanner();
        await services.CreateInitialHippotherapyLandingPage();
        await services.CreateInitialEventsIntroSectionAsync();
        await services.CreateInitialReportsMediaSettingsAsync();
        await services.CreateInitialReportFundsExpendituresSettings();
        await services.CreateInitialMainPageAsync();
    }

    public static async Task SeedVisitorPagesAsync(this IServiceProvider services)
    {
        await using var asyncServiceScope = services.CreateAsyncScope();
        var dbContext = asyncServiceScope.ServiceProvider.GetRequiredService<VictoryCenterDbContext>();

        var existing = await dbContext.VisitorPages.ToListAsync();
        var existingBySlug = existing.ToDictionary(p => p.Slug, StringComparer.OrdinalIgnoreCase);

        var toAdd = new List<VisitorPage>();

        foreach (var page in PageConstants.VisitorPages)
        {
            if (existingBySlug.TryGetValue(page.Slug, out VisitorPage? found))
            {
                found.Title = page.Title;
            }
            else
            {
                toAdd.Add(new() { Slug = page.Slug, Title = page.Title, CreatedAt = DateTimeOffset.UtcNow });
            }
        }

        dbContext.VisitorPages.AddRange(toAdd);
        await dbContext.SaveChangesAsync();
    }

    private static async Task CreateInitialEventsIntroSectionAsync(this IServiceProvider services)
    {
        await using var asyncServiceScope = services.CreateAsyncScope();
        var dbContext = asyncServiceScope.ServiceProvider.GetRequiredService<VictoryCenterDbContext>();
        var timeProvider = asyncServiceScope.ServiceProvider.GetRequiredService<TimeProvider>();

        if (await dbContext.EventsIntroSections.AnyAsync())
        {
            return;
        }

        dbContext.EventsIntroSections.Add(new EventsIntroSection
        {
            EventsBlockTitle = "<p>Що відбувалось</p>",
            PageDescription = "<p>Цей розділ — про ті моменти, коли те, у що ми віримо, стає реальністю. "
                              + "Тут ти знайдеш все: від маленьких зустрічей до великих відкриттів, від перших кроків "
                              + "дітей у стайні до глибоких переживань ветеранів у сідлі.</p>",
            CreatedAt = timeProvider.GetUtcNow(),
        });

        try
        {
            await dbContext.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            if (!await dbContext.EventsIntroSections.AnyAsync())
            {
                throw;
            }
        }
    }

    private static async Task CreateInitialAdminAsync(this IServiceProvider services)
    {
        await using var asyncServiceScope = services.CreateAsyncScope();
        var userManager = asyncServiceScope.ServiceProvider.GetRequiredService<UserManager<AdminUser>>();
        var timeProvider = asyncServiceScope.ServiceProvider.GetRequiredService<TimeProvider>();
        var initialAdminEmail = Environment.GetEnvironmentVariable("INITIAL_ADMIN_EMAIL")
                                ?? throw new InvalidOperationException("INITIAL_ADMIN_EMAIL environment variable is required");
        if (!initialAdminEmail.Contains('@'))
        {
            throw new InvalidOperationException("INITIAL_ADMIN_EMAIL must be a valid email address");
        }

        if (await userManager.FindByEmailAsync(initialAdminEmail) is null)
        {
            var admin = new AdminUser()
            {
                UserName = initialAdminEmail,
                Email = initialAdminEmail,
                CreatedAt = timeProvider.GetUtcNow()
            };

            var initialUserPassword = Environment.GetEnvironmentVariable("INITIAL_ADMIN_PASSWORD")
                                      ?? throw new InvalidOperationException("INITIAL_ADMIN_PASSWORD environment variable is required");
            var identityResult = await userManager.CreateAsync(admin, initialUserPassword);

            if (!identityResult.Succeeded)
            {
                var errors = string.Join(", ", identityResult.Errors.Select(e => e.Description));
                throw new InvalidOperationException($"Failed to create initial admin: {errors}");
            }
        }
    }

    private static async Task CreateInitialLocalizationLanguages(this IServiceProvider services)
    {
        await using var asyncServiceScope = services.CreateAsyncScope();
        var dbContext = asyncServiceScope.ServiceProvider.GetRequiredService<VictoryCenterDbContext>();
        var languages = new List<LocalizationLanguage>
        {
            new()
            {
                Code = "uk",
                Name = "Українська",
                CreatedAt = DateTimeOffset.UtcNow,
            },
            new()
            {
                Code = "en",
                Name = "Англійська",
                CreatedAt = DateTimeOffset.UtcNow,
            }
        };

        foreach (var language in languages)
        {
            if (!await dbContext.LocalizationLanguages.AnyAsync(l => l.Code == language.Code))
            {
                dbContext.LocalizationLanguages.Add(language);
                await dbContext.SaveChangesAsync();
            }
        }
    }

    private static async Task CreateInitialWhoWeArePages(this IServiceProvider services)
    {
        await using var asyncServiceScope = services.CreateAsyncScope();
        var dbContext = asyncServiceScope.ServiceProvider.GetRequiredService<VictoryCenterDbContext>();
        var sections = new List<WhoWeAreSection>
        {
            new()
            {
                SectionType = SectionType.Main,
                Title = "Основне",
                CreatedAt = DateTime.UtcNow,
                Contents = new List<WhoWeAreContent>()
                {
                    new ImageContent()
                    {
                        ContentType = ContentType.Image,
                        ImageId = null,
                    },
                    new TitleContent()
                    {
                        ContentType = ContentType.Title,
                        Title = "ПРОСТІР ДОВІРИ, ТУРБОТИ ТА ТВОЄЇ ВНУТРІШНЬОЇ СИЛИ",
                    },
                    new DescriptionContent()
                    {
                        ContentType = ContentType.Description,
                        Description =
                            "Victory Center — це не про терміни чи цифри. Це про відчуття. Тут ти зупиняєшся в моменті, де зникає напруга, і починається зцілення. Через спільноту, природу й контакт із кіньми ти повертаєшся до себе справжнього/ої. Ми не змінюємо людей. Ми допомагаємо їм згадати, ким вони є.",
                    }
                },
            },
            new()
            {
                SectionType = SectionType.WhatWeDo,
                Title = "Що ми робимо",
                CreatedAt = DateTime.UtcNow,
                Contents = new List<WhoWeAreContent>()
                {
                    new DescriptionContent()
                    {
                        ContentType = ContentType.Description,
                        Description =
                            "Ми створюємо терапевтичні програми, які поєднують взаємодію з кіньми, тілесні практики, контакт із природою, психологічний супровід, спільноту підтримки. Кожна програма адаптується під індивідуальні запити учасників/ць групи.",
                    },
                }
            },
            new()
            {
                SectionType = SectionType.WhoWeSupport,
                Title = "Кого підтримуємо",
                CreatedAt = DateTime.UtcNow,
                Contents = new List<WhoWeAreContent>()
                {
                    new CardContent()
                    {
                        ContentType = ContentType.Card,
                        ImageId = null,
                        Description =
                            "Ветеранів/ок, що повернулися із фронту/полону та прагнуть відновити контакт із собою, своїм тілом та близькими.",
                    },
                    new CardContent()
                    {
                        ContentType = ContentType.Card,
                        ImageId = null,
                        Description =
                            "Волонтерів/ок та цивільних, які відчувають потребу в емоційному відновленні і прагнуть продовжувати підтримувати інших.",
                    },
                    new CardContent()
                    {
                        ContentType = ContentType.Card,
                        ImageId = null,
                        Description =
                            "Дітей, що постраждали від війни та пройшли через втрату, страх, вимушений переїзд. Через ігрову терапію, взаємодію у групах та контакт із тваринами, ми допомагаємо сформувати довіру маленьких українців/ок до оточуючих та повернути відчуття безпеки.",
                    },
                }
            },
            new()
            {
                SectionType = SectionType.Team,
                Title = "Команда",
                CreatedAt = DateTime.UtcNow,
                Contents = new List<WhoWeAreContent>()
                {
                    new ImageContent()
                    {
                        ContentType = ContentType.Image,
                        ImageId = null
                    },
                    new DescriptionContent()
                    {
                        ContentType = ContentType.Description,
                        Description =
                            "Victory Center — це спільна робота психологів, фасилітаторів, координаторів, волонтерів, а також партнерських локацій (ранчо), об’єднаних прагненням створити безпечне середовище для відновлення. Наша команда працює з військовими/ветеранами, дітьми та їхніми родинами, проходить регулярне навчання, дотримується етичного кодексу, не знецінює, а цінує та підтримує",
                    },
                }
            },
            new()
            {
                SectionType = SectionType.People,
                Title = "Люди",
                CreatedAt = DateTime.UtcNow,
                Contents = new List<WhoWeAreContent>()
                {
                    new CardContent()
                    {
                        ContentType = ContentType.Card,
                        ImageId = null,
                        Description =
                            "Учасники/ці, які вірять і довіряють",
                    },
                    new CardContent()
                    {
                        ContentType = ContentType.Card,
                        ImageId = null,
                        Description =
                            "Партнери, які поділяють наші мрії та цінності",
                    },
                    new CardContent()
                    {
                        ContentType = ContentType.Card,
                        ImageId = null,
                        Description =
                            "Волонтери/ки, які поруч, аби підтримати",
                    },
                    new CardContent()
                    {
                        ContentType = ContentType.Card,
                        ImageId = null,
                        Description = "Благодійники/ці, які допомагають втілити ідеї в реальність",
                    },
                }
            },
        };

        var existingSections = await dbContext.WhoWeAreSections
            .Select(c => c.SectionType)
            .ToListAsync();

        var sectionsToAdd = sections
            .Where(section => !existingSections.Contains(section.SectionType))
            .ToList();

        if (sectionsToAdd.Count > 0)
        {
            dbContext.AddRange(sectionsToAdd);
            await dbContext.SaveChangesAsync();
        }
    }

    private static async Task CreateInitialPdfSection(this IServiceProvider services)
    {
        await using var asyncServiceScope = services.CreateAsyncScope();
        var dbContext = asyncServiceScope.ServiceProvider.GetRequiredService<VictoryCenterDbContext>();
        if (await dbContext.PdfSections.AnyAsync())
        {
            return;
        }

        var pdfSection = new PdfSection
        {
            Title = "Результат у звітах",
            Description = "Для того, щоб побачити детальнішу інформацію, завантажте звіт конкретного року. Якщо цікавить щось інше, чи бажаєте дізнатись більше, зверніться до нас",
            CreatedAt = DateTimeOffset.UtcNow
        };

        dbContext.PdfSections.Add(pdfSection);
        await dbContext.SaveChangesAsync();
    }

    private static async Task CreateInitialPartnersPageBanner(this IServiceProvider services)
    {
        await using var asyncServiceScope = services.CreateAsyncScope();
        var dbContext = asyncServiceScope.ServiceProvider.GetRequiredService<VictoryCenterDbContext>();

        var banner = new PartnersPageBanner
        {
            Title = "Ми не одні. І це наша сила",
            Description = "Дякуємо тим, хто разом із нами!",
            CreatedAt = DateTimeOffset.UtcNow,
            ImageId = null
        };

        if (!await dbContext.PartnersPageBanners.AnyAsync())
        {
            dbContext.PartnersPageBanners.Add(banner);
            await dbContext.SaveChangesAsync();
        }
    }

    private static async Task CreateInitialHippotherapyLandingPage(this IServiceProvider services)
    {
        await using var asyncServiceScope = services.CreateAsyncScope();
        var dbContext = asyncServiceScope.ServiceProvider.GetRequiredService<VictoryCenterDbContext>();

        if (await dbContext.HippotherapyLandingPages.AnyAsync())
        {
            return;
        }

        var now = DateTimeOffset.UtcNow;
        const string placeholderReferenceUrl = "https://victorycenter.online/hippotherapy";

        var page = new HippotherapyLandingPage
        {
            CreatedAt = now,
            IntroSection = new HippotherapyLandingPageIntroSection
            {
                Title = "<b><i>Кінь</i></b> не питає, він <b><i>просто поруч</i></b>",
                Description = "Це про зустріч. Між людиною, яка вчиться знову довіряти, і конем, який відповідає без слів. Тут зцілення йде не з розмови, а з присутності.",
                CreatedAt = now,
            },
            DescriptionSection = new HippotherapyLandingPageDescriptionSection
            {
                Title = "<b>Що таке іпотерапія?</b>",
                Description = "Іпотерапія — це форма терапії з використанням коней, яка поєднує тілесну взаємодію, психологічні практики та емоційний контакт. Фокус не на верховій їзді, а на присутності в моменті.<br /><br />У програмі Victory Center коні — не «інструменти», а партнери у процесі відновлення. Їхня чутливість до стану людини допомагає учасникам/цям відчути та пізнати себе — без пояснень, без оцінки, без тиску.",
                CreatedAt = now,
            },
            QuoteSection = new HippotherapyLandingPageQuoteSection
            {
                QuoteText = "«Я не встиг нічого сказати — а кінь уже підійшов. Як він знав?»",
                AuthorName = "<b>Вікторія Яковенко</b>",
                CreatedAt = now,
            },
            HippoventionSection = new HippotherapyLandingPageHippoventionSection
            {
                Title = "<b>Що таке іповенція?</b>",
                Description = "Іповенція — це адаптований підхід, який базується на ідеї відновлення через контакт з конем і тілом, але не є терапією в класичному медичному сенсі.",
                CreatedAt = now,
            },
            HippoventionCenterSection = new HippotherapyLandingPageHippoventionCenterSection
            {
                Title = "В центрі іповенції:",
                Description = "Іповенція для Victory Center - це м'ягка, але глибока взаємодія, яка не обов'язково відбувається в рамках офіційної «терапії».",
                Pros = "Сповільнення<br>Присутність в моменті<br>Безпека без примусу<br>Відкритість до власного стану та відчуттів",
                CreatedAt = now,
            },
            AdvantagesSection = new HippotherapyLandingPageAdvantagesSection
            {
                Title = "Чому саме цей підхід?",
                CreatedAt = now,
                AdvantageCards =
                [
                    new() { Description = "Тіло пам'ятає те, що слова не можуть передати. Робота з конем — це робота на рівні нервової системи.", Priority = 1, CreatedAt = now },
                    new() { Description = "Кінь не питає, що з тобою сталося. Але допомагає щиро відповісти на питання «як ти зараз?».", Priority = 2, CreatedAt = now },
                    new() { Description = "Нервова система людини й коня синхронізуються — це не метафора, а фізіологічна реальність.", Priority = 3, CreatedAt = now },
                    new() { Description = "Людина часто говорить про те, що «мусить сказати». Кінь відчуває те, що є насправді.", Priority = 4, CreatedAt = now },
                ],
            },
            AnalysisSection = new HippotherapyLandingPageAnalysisSection
            {
                Title = "Що показує досвід / наука?",
                Description = "Іпотерапія визнана формою допоміжної терапії при ПТСР, тривожних розладах, порушеннях регуляції емоцій. Взаємодія з конем допомагає повертатися до контролю над власним тілом, відновлювати регулювання дихання і ритму, знижувати тривожність, будувати безпечну прив'язаність до оточення.",
                CreatedAt = now,
            },
            ScientificReferencesSection = new HippotherapyLandingPageScientificReferencesSection
            {
                Title = "Наукові дослідження",
                Description = "Наукові дослідження, що підтверджують ефективність терапії за допомогою коней у роботі з ветеранами та людьми з посттравматичним стресовим розладом.",
                CreatedAt = now,
                ScientificReferences =
                [
                    new() { Name = "Lloyd-Richardson E., Sonatore D., Strong J. \"Integration Horses into Healing\" (EFP.L Research, 2023)", Url = placeholderReferenceUrl, Priority = 1, CreatedAt = now },
                    new() { Name = "Li J., Sanchez-Garcia R. \"Equine-Assisted Interventions for Veterans with Posttraumatic Stress Disorder: A Systematic Review\" (2023)", Url = placeholderReferenceUrl, Priority = 2, CreatedAt = now },
                    new() { Name = "Karol J., Naste T., Price M. and other \"Equine Facilitated Therapy for Complex Trauma (EFT-CT)\" (2017)", Url = placeholderReferenceUrl, Priority = 3, CreatedAt = now },
                    new() { Name = "Clarke J. \"Using Equine Therapy as Mental Health Treatment\" (2024)", Url = placeholderReferenceUrl, Priority = 4, CreatedAt = now },
                    new() { Name = "Maker H. A. \"Equine Assisted Therapy: A Unique and Effective Intervention\" (2019)", Url = placeholderReferenceUrl, Priority = 5, CreatedAt = now },
                ],
            },
            AnotherQuoteSection = new HippotherapyLandingPageAnotherQuoteSection
            {
                QuoteText = "«Ми не говорили. Але я нарешті перестав тікати сам від себе.»",
                AuthorName = "<b>Ветеран, учасник програми</b>",
                CreatedAt = now,
            },
            ParticipantsSection = new HippotherapyLandingPageParticipantsSection
            {
                Title = "Кому підходять програми?",
                CreatedAt = now,
                ParticipantCards =
                [
                    new() { Description = "Люди з досвідом війни, втрати, травми, тривалого стресу (військові, ветерани/ки).", Priority = 1, CreatedAt = now },
                    new() { Description = "Діти з гіперзбудливістю або замкненістю, тривожністю, порушенням контакту.", Priority = 2, CreatedAt = now },
                    new() { Description = "Родини, які пережили розрив, переміщення, втрату близьких.", Priority = 3, CreatedAt = now },
                    new() { Description = "Фахівці екстрених служб та волонтери.", Priority = 4, CreatedAt = now },
                ],
            },
            EthicsSection = new HippotherapyLandingPageEthicsSection
            {
                Title = "Етичні принципи Victory Center",
                Description = "Ми не змушуємо до дії, а дозволяємо кожному рухатися у власному темпі.",
                CreatedAt = now,
                EthicsPrinciples =
                [
                    new() { Text = "Дбаємо про психологічний комфорт учасників/ць: створюємо безпечний простір для взаємодії, де немає місця тиску чи засудженню.", Priority = 1, CreatedAt = now },
                    new() { Text = "Співпрацюємо винятково з ранчо, які дбають про добробут коней та дотримуються етичних принципів поводження із тваринами.", Priority = 2, CreatedAt = now },
                    new() { Text = "Працюємо з кваліфікованими фахівцями, які дотримуються стандартів етичної практики в терапії і соціальній роботі.", Priority = 3, CreatedAt = now },
                    new() { Text = "Забезпечуємо повну приватність і конфіденційність особистої інформації учасників/ць.", Priority = 4, CreatedAt = now },
                ],
            },
        };

        dbContext.HippotherapyLandingPages.Add(page);
        await dbContext.SaveChangesAsync();
    }

    private static async Task CreateInitialReportsMediaSettingsAsync(this IServiceProvider services)
    {
        await using var asyncServiceScope = services.CreateAsyncScope();
        var dbContext = asyncServiceScope.ServiceProvider.GetRequiredService<VictoryCenterDbContext>();

        if (!await dbContext.ChangedLivesBlocks.AnyAsync())
        {
            var changedLives = new ChangedLivesBlock
            {
                Title = "Змінено життів",
                TitleEn = "Changed lives",
                ChangedLivesCount = 205,
                CreatedAt = DateTimeOffset.UtcNow,
                ImageId = null
            };
            dbContext.ChangedLivesBlocks.Add(changedLives);
        }

        if (!await dbContext.CollectedFundsBlocks.AnyAsync())
        {
            var collectedFunds = new CollectedFundsBlock
            {
                Title = "Зібрано коштів на реабілітацію",
                TitleEn = "Collected funds for rehabilitation",
                CreatedAt = DateTimeOffset.UtcNow,
                ImageId = null
            };
            dbContext.CollectedFundsBlocks.Add(collectedFunds);
        }

        await dbContext.SaveChangesAsync();
    }

    private static async Task CreateInitialReportFundsExpendituresSettings(this IServiceProvider services)
    {
        await using var asyncServiceScope = services.CreateAsyncScope();
        var repositoryWrapper = asyncServiceScope.ServiceProvider.GetRequiredService<IRepositoryWrapper>();
        var timeProvider = asyncServiceScope.ServiceProvider.GetRequiredService<TimeProvider>();
        var settingsResult = await ReportFundsExpendituresSettingsHelper.GetOrCreateSettingsAsync(repositoryWrapper, timeProvider);

        if (settingsResult.IsFailed)
        {
            throw new InvalidOperationException(settingsResult.Errors[0].Message);
        }
    }

    private static async Task CreateInitialMainPageAsync(this IServiceProvider services)
    {
        var logger = services.GetRequiredService<ILogger<Program>>();
        await using var asyncServiceScope = services.CreateAsyncScope();
        var dbContext = asyncServiceScope.ServiceProvider.GetRequiredService<VictoryCenterDbContext>();
        var timeProvider = asyncServiceScope.ServiceProvider.GetRequiredService<TimeProvider>();

        if (await dbContext.MainPages.AnyAsync())
        {
            await using var transaction = await dbContext.Database.BeginTransactionAsync();
            var existingPage = await dbContext.MainPages
                .FromSqlRaw("SELECT * FROM MainPages WITH (UPDLOCK, HOLDLOCK)")
                .AsSplitQuery()
                .Include(p => p.ImpactStatistics)!.ThenInclude(s => s!.Metrics)
                .SingleOrDefaultAsync();

            if (existingPage?.ImpactStatistics is { } statistics)
            {
                await SeedMissingMetricsAsync(dbContext, statistics, timeProvider, logger);
            }

            await transaction.CommitAsync();
            return;
        }

        var mainPage = new MainPageEntity
        {
            Title = "Коні з досвідом зцілення",
            Description = "Коли тіло та душа відновлюються — народжується справжня сила.",
            CreatedAt = timeProvider.GetUtcNow(),
            ImageId = null,

            MainAboutUs = new MainAboutUs
            {
                Title = string.Empty,
                Description = string.Empty,
                CreatedAt = timeProvider.GetUtcNow()
            },
            MainPartners = new MainPartners
            {
                Title = string.Empty,
                Description = string.Empty,
                CreatedAt = timeProvider.GetUtcNow()
            },
            MainDonations = new MainDonations
            {
                Title = string.Empty,
                Description = string.Empty,
                ImageId = null,
                CreatedAt = timeProvider.GetUtcNow()
            },
            ImpactStatistics = new ImpactStatistics
            {
                Title = string.Empty,
                ImageId = null,
                CreatedAt = timeProvider.GetUtcNow(),
                Metrics = CreateDefaultMetrics(timeProvider)
            }
        };

        dbContext.MainPages.Add(mainPage);
        PreferDefaultLegacyTypes(dbContext, mainPage.ImpactStatistics.Metrics);

        try
        {
            await dbContext.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (IsUniqueConstraintViolation(ex))
        {
            logger.LogInformation(ex, "MainPage was already seeded by a concurrent instance; skipping.");
        }
    }

    private static List<Metric> CreateDefaultMetrics(TimeProvider timeProvider)
    {
        return [.. DefaultMetrics.Select((metric, index) => new Metric
        {
            Kind = metric.Kind,
            Name = metric.Name,
            Priority = index,
            CreatedAt = timeProvider.GetUtcNow(),
        })];
    }

    // The DbContext keeps the preferred type when it is still free in the block.
    private static void PreferDefaultLegacyTypes(VictoryCenterDbContext dbContext, IEnumerable<Metric> metrics)
    {
        foreach (var metric in metrics)
        {
            dbContext.Entry(metric).Property(Metric.LegacyTypeProperty).CurrentValue =
                DefaultMetrics.Single(defaultMetric => defaultMetric.Name == metric.Name).LegacyType;
        }
    }

    private static async Task SeedMissingMetricsAsync(
        VictoryCenterDbContext dbContext,
        ImpactStatistics statistics,
        TimeProvider timeProvider,
        ILogger logger)
    {
        var standardCount = statistics.Metrics.Count(m => m.Kind == MetricKind.Standard);
        var raisedFundsCount = statistics.Metrics.Count(m => m.Kind == MetricKind.RaisedFunds);

        // Adding to an over-full block would create a fifth metric; leave it for a manual fix.
        if (standardCount > MainPageConstants.ImpactStatistic.ExactStandardMetricCount ||
            raisedFundsCount > MainPageConstants.ImpactStatistic.ExactRaisedFundsMetricCount)
        {
            logger.LogWarning(
                "Impact statistics block {StatisticsId} has {StandardCount} Standard and {RaisedFundsCount} RaisedFunds metrics, " +
                "but exactly {RequiredStandardCount} and {RequiredRaisedFundsCount} are required. Missing metrics were not seeded; fix the block manually.",
                statistics.Id,
                standardCount,
                raisedFundsCount,
                MainPageConstants.ImpactStatistic.ExactStandardMetricCount,
                MainPageConstants.ImpactStatistic.ExactRaisedFundsMetricCount);
            return;
        }

        var missingMetrics = CreateMissingDefaultMetrics(statistics.Metrics, timeProvider);
        if (missingMetrics.Count == 0)
        {
            return;
        }

        var priority = statistics.Metrics.Count == 0 ? -1 : statistics.Metrics.Max(m => m.Priority);
        foreach (var metric in missingMetrics)
        {
            priority = checked(priority + 1);
            metric.Priority = priority;
            statistics.Metrics.Add(metric);
        }

        dbContext.ChangeTracker.DetectChanges();
        PreferDefaultLegacyTypes(dbContext, missingMetrics);
        await dbContext.SaveChangesAsync();
    }

    /// <summary>
    /// Returns the default metrics needed to fill an existing block up to the required kind composition.
    /// Standard metrics can be renamed, so a missing one cannot be identified exactly; default names that
    /// are not already used in the block are preferred.
    /// </summary>
    private static List<Metric> CreateMissingDefaultMetrics(ICollection<Metric> existingMetrics, TimeProvider timeProvider)
    {
        var existingNames = existingMetrics.Select(m => m.Name).ToHashSet();

        return CreateDefaultMetrics(timeProvider)
            .GroupBy(m => m.Kind)
            .SelectMany(defaults =>
            {
                var missingCount = defaults.Count() - existingMetrics.Count(m => m.Kind == defaults.Key);
                return defaults.OrderBy(m => existingNames.Contains(m.Name)).Take(Math.Max(missingCount, 0));
            })
            .OrderBy(m => m.Priority)
            .ToList();
    }

    private static bool IsUniqueConstraintViolation(DbUpdateException ex)
    {
        return ex.InnerException is Microsoft.Data.SqlClient.SqlException sqlEx
            && sqlEx.Errors.Cast<Microsoft.Data.SqlClient.SqlError>().Any(e => e.Number is 2601 or 2627);
    }

    private static void AddOpenApi(this IServiceCollection services)
    {
        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen(c =>
        {
            c.OperationFilter<ContentLockOperationFilter>();
            c.SwaggerDoc("v1", new OpenApiInfo
            {
                Title = "VictoryCenter API",
                Version = "v1"
            });
            c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
            {
                Description = "JWT Authorization header using the Bearer scheme. Example: \"Bearer {token}\"",
                Name = "Authorization",
                In = ParameterLocation.Header,
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT"
            });

            c.AddSecurityRequirement(new OpenApiSecurityRequirement
            {
                {
                    new OpenApiSecurityScheme
                    {
                        Reference = new OpenApiReference
                        {
                            Type = ReferenceType.SecurityScheme,
                            Id = "Bearer"
                        }
                    },
                    []
                }
            });
        });
    }

    private static IServiceCollection ConfigureBlob(this IServiceCollection services, IConfiguration configuration)
    {
        var blobSection = configuration.GetSection("BlobEnvironmentVariables");
        var serviceType = blobSection.GetValue<string>("ServiceType");

        switch (serviceType)
        {
            case LocalStorageProvider:
                services.AddOptions<BlobEnvironmentVariables>()
                    .Bind(blobSection.GetSection(LocalStorageProvider))
                    .ValidateDataAnnotations()
                    .PostConfigure<IWebHostEnvironment>((options, env) =>
                    {
                        options.RootPath = env.WebRootPath;
                    });
                services.AddScoped<BlobService>();
                services.AddScoped<IBlobService, ImageStorageService>();
                break;

            case AzureStorageProvider:
                services.AddOptions<BlobEnvironmentVariables>().Bind(blobSection.GetSection(AzureStorageProvider))
                    .ValidateDataAnnotations();
                services.AddScoped<BlobService>();
                services.AddScoped<IBlobService, ImageStorageService>();
                break;

            default:
                throw new InvalidOperationException($"Unsupported Blob Service Type: {serviceType}");
        }

        return services;
    }

    private static IServiceCollection ConfigurePdf(this IServiceCollection services, IConfiguration configuration)
    {
        var blobSection = configuration.GetSection("BlobEnvironmentVariables");
        var serviceType = blobSection.GetValue<string>("ServiceType");

        switch (serviceType)
        {
            case LocalStorageProvider:
                services.AddOptions<PdfEnvironmentVariables>()
                    .Bind(blobSection.GetSection(LocalStorageProvider))
                    .ValidateDataAnnotations()
                    .PostConfigure<IWebHostEnvironment>((options, env) =>
                    {
                        options.RootPath = env.WebRootPath;
                    });
                services.AddScoped<PdfService>();
                services.AddScoped<IPdfService, PdfStorageService>();
                break;

            case AzureStorageProvider:
                services.AddOptions<PdfEnvironmentVariables>()
                    .Bind(blobSection.GetSection(AzureStorageProvider))
                    .ValidateDataAnnotations();
                services.AddScoped<PdfService>();
                services.AddScoped<IPdfService, PdfStorageService>();
                break;

            default:
                throw new InvalidOperationException($"Unsupported Blob Service Type: {serviceType}");
        }

        return services;
    }

    private static void ScanInterfacesAndRegisterImplementations(this IServiceCollection services, Assembly assembly, Type interfaceType, ServiceLifetime lifetime)
    {
        var types = assembly.GetTypes().Where(x => !x.IsAbstract && x.IsClass);

        foreach (var type in types)
        {
            var interfaces = type.GetInterfaces();

            if (interfaceType.IsGenericTypeDefinition)
            {
                var matchingInterfaces = interfaces.Where(i => i.IsGenericType && i.GetGenericTypeDefinition() == interfaceType);
                foreach (var matchingInterface in matchingInterfaces)
                {
                    services.Add(new ServiceDescriptor(matchingInterface, type, lifetime));
                }
            }
            else
            {
                if (interfaces.Contains(interfaceType))
                {
                    services.Add(new ServiceDescriptor(interfaceType, type, lifetime));
                }
            }
        }
    }

    private static IServiceCollection ConfigureEmail(this IServiceCollection services, IConfiguration configuration)
    {
        var emailOptions = configuration.GetValidated<EmailOptions>(EmailOptions.Position);

        switch (emailOptions.EmailProvider)
        {
            case EmailProvider.Resend:
                if (emailOptions.ResendApiToken is null)
                {
                    throw new InvalidOperationException(
                        "When the EmailOptions:EmailProvider option is set to 'Resend', " +
                        "EmailOptions:ResendApiToken (RESEND_API_TOKEN env) must not be null");
                }

                services.AddHttpClient<ResendClient>();
                services.Configure<ResendClientOptions>(o =>
                {
                    o.ApiToken = emailOptions.ResendApiToken;
                });
                services.AddTransient<IResend, ResendClient>();
                services.AddScoped<IEmailSender, ResendEmailSender>();
                break;
            case EmailProvider.Dummy:
                services.AddScoped<IEmailSender, DummyEmailSender>();
                break;
            default:
                throw new InvalidOperationException(
                    $"Unsupported EmailProvider value: '{emailOptions.EmailProvider}'. "
                    + "Valid values are 'Resend' and 'Dummy'.");
        }

        return services;
    }
}

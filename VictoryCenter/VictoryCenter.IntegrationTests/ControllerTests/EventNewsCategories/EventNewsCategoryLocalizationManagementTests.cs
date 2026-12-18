using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using VictoryCenter.BLL.Constants;
using VictoryCenter.BLL.DTOs.Admin.EventNewsCategories;
using VictoryCenter.BLL.DTOs.Admin.Localization.EventNewsCategories;
using VictoryCenter.BLL.DTOs.Public.EventsPage;
using VictoryCenter.DAL.Enums;
using EventNewsEntity = VictoryCenter.DAL.Entities.EventNews;
using VictoryCenter.IntegrationTests.Utils;
using VictoryCenter.IntegrationTests.Utils.DbFixture;

namespace VictoryCenter.IntegrationTests.ControllerTests.EventNewsCategories;

public class EventNewsCategoryLocalizationManagementTests : BaseTestClass
{
    public EventNewsCategoryLocalizationManagementTests(IntegrationTestDbFixture fixture)
        : base(fixture)
    {
    }

    [Fact]
    public async Task LocalizationManagement_ShouldSupportAuthorizedCrud()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var categoryName = $"Cat{suffix}";
        var localizedName = $"Loc{suffix}";
        var updatedLocalizedName = $"Upd{suffix}";
        var renamedCategory = $"Ren{suffix}";
        var language = await Fixture.DbContext.LocalizationLanguages.AsNoTracking().FirstAsync();

        var createCategoryResponse = await Fixture.HttpClient.PostAsJsonAsync(
            "/api/EventNewsCategories",
            new CreateEventNewsCategoryDto { Name = categoryName });
        createCategoryResponse.EnsureSuccessStatusCode();
        var category = await createCategoryResponse.Content.ReadFromJsonAsync<AdminEventNewsCategoryDto>();
        Assert.NotNull(category);

        var createLocalizationResponse = await Fixture.HttpClient.PostAsJsonAsync(
            "/api/EventNewsCategoryLocalizations",
            new CreateEventNewsCategoryLocalizationDto
            {
                EntityId = category.Id,
                LanguageId = language.Id,
                Name = localizedName
            });
        Assert.Equal(HttpStatusCode.OK, createLocalizationResponse.StatusCode);
        var localization = await createLocalizationResponse.Content
            .ReadFromJsonAsync<AdminEventNewsCategoryLocalizationDto>();
        Assert.NotNull(localization);
        Assert.Equal(language.Id, localization.Language.Id);
        Assert.Equal(language.Code, localization.Language.Code);
        Assert.Equal(TranslationStatus.Relevant, localization.TranslationStatus);

        var updateLocalizationResponse = await Fixture.HttpClient.PutAsJsonAsync(
            $"/api/EventNewsCategoryLocalizations/{category.Id}/{language.Id}",
            new UpdateEventNewsCategoryLocalizationDto { Name = updatedLocalizedName });
        Assert.Equal(HttpStatusCode.OK, updateLocalizationResponse.StatusCode);

        var updateCategoryResponse = await Fixture.HttpClient.PutAsJsonAsync(
            $"/api/EventNewsCategories/{category.Id}",
            new UpdateEventNewsCategoryDto { Name = renamedCategory });
        Assert.Equal(HttpStatusCode.OK, updateCategoryResponse.StatusCode);

        var getLocalizationsResponse = await Fixture.HttpClient.GetAsync(
            $"/api/EventNewsCategoryLocalizations/entityId/{category.Id}");
        Assert.Equal(HttpStatusCode.OK, getLocalizationsResponse.StatusCode);
        var localizations = await getLocalizationsResponse.Content
            .ReadFromJsonAsync<List<AdminEventNewsCategoryLocalizationDto>>();
        var updatedLocalization = Assert.Single(localizations!);
        Assert.Equal(updatedLocalizedName, updatedLocalization.Name);
        Assert.Equal(TranslationStatus.Outdated, updatedLocalization.TranslationStatus);

        var categories = await Fixture.HttpClient.GetFromJsonAsync<List<AdminEventNewsCategoryDto>>(
            "/api/EventNewsCategories");
        var categoryWithLocalization = Assert.Single(categories!, item => item.Id == category.Id);
        Assert.Single(categoryWithLocalization.Localizations);

        var deleteLocalizationResponse = await Fixture.HttpClient.DeleteAsync(
            $"/api/EventNewsCategoryLocalizations/{category.Id}/{language.Id}");
        Assert.Equal(HttpStatusCode.OK, deleteLocalizationResponse.StatusCode);

        var deleteCategoryResponse = await Fixture.HttpClient.DeleteAsync(
            $"/api/EventNewsCategories/{category.Id}");
        Assert.Equal(HttpStatusCode.OK, deleteCategoryResponse.StatusCode);
    }

    [Fact]
    public async Task DeleteCategory_ShouldDeleteEnglishTranslationAndNotDisplayOnPublicEventsPage()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var categoryName = $"Cat{suffix}";
        var localizedEnglishName = $"EnCat{suffix}";
        var englishLanguage = await Fixture.DbContext.LocalizationLanguages
            .AsNoTracking()
            .FirstAsync(l => l.Code == "en");

        // 1. Create default (UKR) category
        var category = await CreateCategoryAsync(categoryName);

        // 2. Add English translation
        var createLocalizationResponse = await Fixture.HttpClient.PostAsJsonAsync(
            "/api/EventNewsCategoryLocalizations",
            new CreateEventNewsCategoryLocalizationDto
            {
                EntityId = category.Id,
                LanguageId = englishLanguage.Id,
                Name = localizedEnglishName
            });
        createLocalizationResponse.EnsureSuccessStatusCode();

        // Only categories with published events/news are shown on the public Events page
        var publishedEventNews = new EventNewsEntity
        {
            Title = $"Event{suffix}",
            Description = $"Description{suffix}",
            Slug = $"event-{suffix}",
            Resource = $"Resource{suffix}",
            PublishedAt = DateTimeOffset.UtcNow,
            Status = Status.Published,
            CreatedAt = DateTimeOffset.UtcNow,
            CategoryId = category.Id,
            Priority = 1
        };
        Fixture.DbContext.EventNews.Add(publishedEventNews);
        await Fixture.DbContext.SaveChangesAsync();

        // 3. Verify category and English translation exist on public Events page
        var publicEventsPageResponse = await Fixture.HttpClient.GetAsync("/api/EventsPage/public");
        publicEventsPageResponse.EnsureSuccessStatusCode();
        var publicPage = await publicEventsPageResponse.Content.ReadFromJsonAsync<PublicEventsPageDto>();
        Assert.NotNull(publicPage);
        var publicCategory = Assert.Single(publicPage.Categories, c => c.Id == category.Id);
        var publicEnglishLoc = Assert.Single(publicCategory.Localizations, l => l.Language.Code == "en");
        Assert.Equal(localizedEnglishName, publicEnglishLoc.Name);

        // 4. Delete the category
        Fixture.DbContext.EventNews.Remove(publishedEventNews);
        await Fixture.DbContext.SaveChangesAsync();
        Fixture.DbContext.ChangeTracker.Clear();

        var deleteCategoryResponse = await Fixture.HttpClient.DeleteAsync($"/api/EventNewsCategories/{category.Id}");
        Assert.Equal(HttpStatusCode.OK, deleteCategoryResponse.StatusCode);

        // 5. Verify the category's English translation is deleted (endpoint returns 404)
        var getLocalizationResponse = await Fixture.HttpClient.GetAsync(
            $"/api/EventNewsCategoryLocalizations/entityId/{category.Id}");
        Assert.Equal(HttpStatusCode.NotFound, getLocalizationResponse.StatusCode);

        // Verify localization record no longer exists in DbContext
        Assert.False(await Fixture.DbContext.EventNewsCategoryLocalizations
            .AsNoTracking()
            .AnyAsync(l => l.EntityId == category.Id));

        // 6. Verify category is NOT displayed on the public Events page
        var updatedPublicEventsPageResponse = await Fixture.HttpClient.GetAsync("/api/EventsPage/public");
        updatedPublicEventsPageResponse.EnsureSuccessStatusCode();
        var updatedPublicPage = await updatedPublicEventsPageResponse.Content.ReadFromJsonAsync<PublicEventsPageDto>();
        Assert.NotNull(updatedPublicPage);
        Assert.DoesNotContain(updatedPublicPage.Categories, c => c.Id == category.Id);
    }

    [Fact]
    public async Task CreateLocalization_ShouldRejectDuplicateEntityLanguagePairAndLocalizedName()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var language = await Fixture.DbContext.LocalizationLanguages.AsNoTracking().FirstAsync();
        var firstCategory = await CreateCategoryAsync($"One{suffix}");
        var secondCategory = await CreateCategoryAsync($"Two{suffix}");
        var localizedName = $"Loc{suffix}";
        var localization = new CreateEventNewsCategoryLocalizationDto
        {
            EntityId = firstCategory.Id,
            LanguageId = language.Id,
            Name = localizedName
        };

        var firstResponse = await Fixture.HttpClient.PostAsJsonAsync(
            "/api/EventNewsCategoryLocalizations",
            localization);
        var duplicatePairResponse = await Fixture.HttpClient.PostAsJsonAsync(
            "/api/EventNewsCategoryLocalizations",
            localization);
        var duplicateNameResponse = await Fixture.HttpClient.PostAsJsonAsync(
            "/api/EventNewsCategoryLocalizations",
            localization with { EntityId = secondCategory.Id });

        Assert.Equal(HttpStatusCode.OK, firstResponse.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, duplicatePairResponse.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, duplicateNameResponse.StatusCode);
        Assert.Contains(
            EventNewsCategoryConstants.LocalizationAlreadyExists,
            await duplicatePairResponse.Content.ReadAsStringAsync());
        Assert.Contains(
            EventNewsCategoryConstants.DuplicateLocalizedName,
            await duplicateNameResponse.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task LocalizationManagement_ShouldReturnNotFoundForMissingResources()
    {
        const long missingId = long.MaxValue;
        var language = await Fixture.DbContext.LocalizationLanguages.AsNoTracking().FirstAsync();
        var category = await CreateCategoryAsync($"Cat{Guid.NewGuid():N}"[..11]);

        var createResponse = await Fixture.HttpClient.PostAsJsonAsync(
            "/api/EventNewsCategoryLocalizations",
            new CreateEventNewsCategoryLocalizationDto
            {
                EntityId = missingId,
                LanguageId = language.Id,
                Name = "Missing"
            });
        var missingLanguageResponse = await Fixture.HttpClient.PostAsJsonAsync(
            "/api/EventNewsCategoryLocalizations",
            new CreateEventNewsCategoryLocalizationDto
            {
                EntityId = category.Id,
                LanguageId = missingId,
                Name = "Missing"
            });
        var getResponse = await Fixture.HttpClient.GetAsync(
            $"/api/EventNewsCategoryLocalizations/entityId/{missingId}");
        var updateResponse = await Fixture.HttpClient.PutAsJsonAsync(
            $"/api/EventNewsCategoryLocalizations/{missingId}/{language.Id}",
            new UpdateEventNewsCategoryLocalizationDto { Name = "Missing" });
        var deleteResponse = await Fixture.HttpClient.DeleteAsync(
            $"/api/EventNewsCategoryLocalizations/{missingId}/{language.Id}");

        Assert.Equal(HttpStatusCode.NotFound, createResponse.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, missingLanguageResponse.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, getResponse.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, updateResponse.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, deleteResponse.StatusCode);
    }

    [Fact]
    public async Task LocalizationMutations_ShouldRequireAuthorization()
    {
        using var anonymousClient = Fixture.Factory.CreateClient();

        var response = await anonymousClient.PostAsJsonAsync(
            "/api/EventNewsCategoryLocalizations",
            new CreateEventNewsCategoryLocalizationDto
            {
                EntityId = 1,
                LanguageId = 1,
                Name = "Unauthorized"
            });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private async Task<AdminEventNewsCategoryDto> CreateCategoryAsync(string name)
    {
        var response = await Fixture.HttpClient.PostAsJsonAsync(
            "/api/EventNewsCategories",
            new CreateEventNewsCategoryDto { Name = name });
        response.EnsureSuccessStatusCode();

        return (await response.Content.ReadFromJsonAsync<AdminEventNewsCategoryDto>())!;
    }
}

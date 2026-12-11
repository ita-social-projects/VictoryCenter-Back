using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using VictoryCenter.BLL.DTOs.Admin.Localization.ScientificPublications;
using VictoryCenter.BLL.DTOs.Admin.ScientificPublications;
using VictoryCenter.BLL.Enums;
using VictoryCenter.DAL.Entities;
using VictoryCenter.DAL.Entities.Localization;
using VictoryCenter.DAL.Enums;
using VictoryCenter.IntegrationTests.Utils;
using VictoryCenter.IntegrationTests.Utils.DbFixture;

namespace VictoryCenter.IntegrationTests.ControllerTests.ScientificPublications;

public class ScientificPublicationLocalizationsControllerTests : BaseTestClass
{
    private const string ItemsUrl = "/api/ScientificPublications";
    private const string LocalizationsUrl = "/api/ScientificPublicationLocalizations";

    public ScientificPublicationLocalizationsControllerTests(IntegrationTestDbFixture fixture)
        : base(fixture)
    {
    }

    [Fact]
    public async Task Create_ValidTranslation_ShouldBeReadableByAdminAndPublicEndpoints()
    {
        var item = await AddPublicationAsync(Status.Published, priority: 1);
        var english = await GetEnglishAsync();

        var response = await CreateTranslationAsync(item.Id, english.Id, "  English title  ", "  English description  ");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<ScientificPublicationLocalizationDto>();
        Assert.Equal("English title", created!.Title);
        Assert.Equal("English description", created.Description);
        Assert.Equal(TranslationStatus.Relevant, created.TranslationStatus);

        var admin = await Fixture.HttpClient.GetFromJsonAsync<List<ScientificPublicationLocalizationDto>>(
            $"{LocalizationsUrl}/admin/entityId/{item.Id}");
        using var anonymousClient = Fixture.Factory.CreateClient();
        var publicByEntity = await anonymousClient.GetFromJsonAsync<List<ScientificPublicationLocalizationDto>>(
            $"{LocalizationsUrl}/entityId/{item.Id}");
        var publicByLanguage = await anonymousClient.GetFromJsonAsync<List<ScientificPublicationLocalizationDto>>(
            $"{LocalizationsUrl}/languageId/{english.Id}");
        Assert.Single(admin!);
        Assert.Equal("English title", Assert.Single(publicByEntity!).Title);
        Assert.Equal("English title", Assert.Single(publicByLanguage!).Title);
    }

    [Fact]
    public async Task PublicEndpoints_ShouldNotExposeUnpublishedTranslations()
    {
        var published = await AddPublicationAsync(Status.Published, priority: 1);
        var draft = await AddPublicationAsync(Status.Draft, priority: 2);
        var english = await GetEnglishAsync();
        (await CreateTranslationAsync(published.Id, english.Id, "Published title", "Description")).EnsureSuccessStatusCode();
        (await CreateTranslationAsync(draft.Id, english.Id, "Draft title", "Description")).EnsureSuccessStatusCode();

        using var anonymousClient = Fixture.Factory.CreateClient();
        var byEntity = await anonymousClient.GetAsync($"{LocalizationsUrl}/entityId/{draft.Id}");
        var byLanguage = await anonymousClient.GetFromJsonAsync<List<ScientificPublicationLocalizationDto>>(
            $"{LocalizationsUrl}/languageId/{english.Id}");

        Assert.Equal(HttpStatusCode.NotFound, byEntity.StatusCode);
        Assert.Equal(published.Id, Assert.Single(byLanguage!).EntityId);
    }

    [Fact]
    public async Task PublicEndpoints_AfterUnpublishing_ShouldHideTranslations()
    {
        var item = await AddPublicationAsync(Status.Published, priority: 1);
        var english = await GetEnglishAsync();
        (await CreateTranslationAsync(item.Id, english.Id, "Title", "Description")).EnsureSuccessStatusCode();
        (await Fixture.HttpClient.PutAsJsonAsync(
            $"{ItemsUrl}/{item.Id}/status",
            new UpdateScientificPublicationStatusDto { Status = Status.Draft })).EnsureSuccessStatusCode();

        using var anonymousClient = Fixture.Factory.CreateClient();
        var byEntity = await anonymousClient.GetAsync($"{LocalizationsUrl}/entityId/{item.Id}");
        var byLanguage = await anonymousClient.GetFromJsonAsync<List<ScientificPublicationLocalizationDto>>(
            $"{LocalizationsUrl}/languageId/{english.Id}");

        Assert.Equal(HttpStatusCode.NotFound, byEntity.StatusCode);
        Assert.Empty(byLanguage!);
    }

    [Fact]
    public async Task AdminEndpoints_ShouldExposeTranslationsOfUnpublishedPublications()
    {
        var draft = await AddPublicationAsync(Status.Draft, priority: 1);
        var english = await GetEnglishAsync();
        (await CreateTranslationAsync(draft.Id, english.Id, "Draft title", "Description")).EnsureSuccessStatusCode();

        var byEntity = await Fixture.HttpClient.GetFromJsonAsync<List<ScientificPublicationLocalizationDto>>(
            $"{LocalizationsUrl}/admin/entityId/{draft.Id}");
        var byLanguage = await Fixture.HttpClient.GetFromJsonAsync<List<ScientificPublicationLocalizationDto>>(
            $"{LocalizationsUrl}/admin/languageId/{english.Id}");

        Assert.Single(byEntity!);
        Assert.Single(byLanguage!);
    }

    [Fact]
    public async Task Create_DuplicateTranslation_ShouldReturnBadRequest()
    {
        var item = await AddPublicationAsync(Status.Draft, priority: 1);
        var english = await GetEnglishAsync();
        (await CreateTranslationAsync(item.Id, english.Id, "First", "First")).EnsureSuccessStatusCode();

        var response = await CreateTranslationAsync(item.Id, english.Id, "Second", "Second");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Create_PrimaryLanguage_ShouldBeRejected()
    {
        var item = await AddPublicationAsync(Status.Draft, priority: 1);
        var primary = await Fixture.DbContext.LocalizationLanguages.AsNoTracking().FirstAsync(l => l.Code == "uk");

        var response = await CreateTranslationAsync(item.Id, primary.Id, "Title", "Description");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.False(await Fixture.DbContext.ScientificPublicationLocalizations.AnyAsync());
    }

    [Theory]
    [InlineData("", "Description")]
    [InlineData("Title", "  ")]
    public async Task Create_BlankFields_ShouldReturnBadRequest(string title, string description)
    {
        var item = await AddPublicationAsync(Status.Draft, priority: 1);
        var english = await GetEnglishAsync();

        var response = await CreateTranslationAsync(item.Id, english.Id, title, description);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Create_MissingPublicationOrLanguage_ShouldReturnNotFound()
    {
        var item = await AddPublicationAsync(Status.Draft, priority: 1);
        var english = await GetEnglishAsync();

        var missingItem = await CreateTranslationAsync(long.MaxValue, english.Id, "Title", "Description");
        var missingLanguage = await CreateTranslationAsync(item.Id, long.MaxValue, "Title", "Description");

        Assert.Equal(HttpStatusCode.NotFound, missingItem.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, missingLanguage.StatusCode);
    }

    [Fact]
    public async Task Update_ShouldChangeTextAndMarkRelevant()
    {
        var item = await AddPublicationAsync(Status.Draft, priority: 1);
        var english = await GetEnglishAsync();
        Fixture.DbContext.ScientificPublicationLocalizations.Add(new ScientificPublicationLocalization
        {
            EntityId = item.Id,
            LanguageId = english.Id,
            Title = "Old",
            Description = "Old",
            TranslationStatus = TranslationStatus.Outdated,
            CreatedAt = DateTimeOffset.UtcNow
        });
        await Fixture.DbContext.SaveChangesAsync();

        var response = await Fixture.HttpClient.PutAsJsonAsync(
            $"{LocalizationsUrl}/{item.Id}/{english.Id}",
            new UpdateScientificPublicationLocalizationDto { Title = " New title ", Description = " New description " });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var stored = await Fixture.DbContext.ScientificPublicationLocalizations.AsNoTracking().SingleAsync();
        Assert.Equal("New title", stored.Title);
        Assert.Equal("New description", stored.Description);
        Assert.Equal(TranslationStatus.Relevant, stored.TranslationStatus);
    }

    [Fact]
    public async Task Update_MissingTranslation_ShouldReturnNotFound()
    {
        var response = await Fixture.HttpClient.PutAsJsonAsync(
            $"{LocalizationsUrl}/{long.MaxValue}/2",
            new UpdateScientificPublicationLocalizationDto { Title = "Title", Description = "Description" });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Delete_ShouldRemoveTranslation()
    {
        var item = await AddPublicationAsync(Status.Published, priority: 1);
        var english = await GetEnglishAsync();
        (await CreateTranslationAsync(item.Id, english.Id, "Title", "Description")).EnsureSuccessStatusCode();

        var response = await Fixture.HttpClient.DeleteAsync($"{LocalizationsUrl}/{item.Id}/{english.Id}");
        var again = await Fixture.HttpClient.DeleteAsync($"{LocalizationsUrl}/{item.Id}/{english.Id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, again.StatusCode);
        Assert.False(await Fixture.DbContext.ScientificPublicationLocalizations.AnyAsync());
    }

    [Fact]
    public async Task ChangingSourceText_ShouldMarkTranslationsOutdatedAndShowInFilter()
    {
        var item = await AddPublicationAsync(Status.Published, priority: 1);
        var english = await GetEnglishAsync();
        (await CreateTranslationAsync(item.Id, english.Id, "Title", "Description")).EnsureSuccessStatusCode();
        using var form = new MultipartFormDataContent
        {
            { new StringContent("Changed title"), "Title" },
            { new StringContent(item.Description), "Description" },
            { new StringContent("1"), "Status" },
            { new StringContent(item.ExternalUrl!), "ExternalUrl" }
        };

        (await Fixture.HttpClient.PutAsync($"{ItemsUrl}/{item.Id}", form)).EnsureSuccessStatusCode();

        var outdated = await Fixture.HttpClient.GetFromJsonAsync<List<ScientificPublicationDto>>(
            $"{ItemsUrl}?translationStatusFilter={TranslationStatusFilter.Outdated}");
        Assert.Equal(item.Id, Assert.Single(outdated!).Id);
        Assert.Equal(
            TranslationStatus.Outdated,
            (await Fixture.DbContext.ScientificPublicationLocalizations.AsNoTracking().SingleAsync()).TranslationStatus);
    }

    [Theory]
    [InlineData("GET", LocalizationsUrl + "/admin/entityId/1")]
    [InlineData("GET", LocalizationsUrl + "/admin/languageId/1")]
    [InlineData("POST", LocalizationsUrl)]
    [InlineData("PUT", LocalizationsUrl + "/1/2")]
    [InlineData("DELETE", LocalizationsUrl + "/1/2")]
    public async Task AdminEndpoints_Anonymous_ShouldReturnUnauthorized(string method, string url)
    {
        using var anonymousClient = Fixture.Factory.CreateClient();
        using var request = new HttpRequestMessage(new HttpMethod(method), url)
        {
            Content = method is "POST" or "PUT" ? JsonContent.Create(new { }) : null
        };

        var response = await anonymousClient.SendAsync(request);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private async Task<HttpResponseMessage> CreateTranslationAsync(
        long entityId,
        long languageId,
        string title,
        string description)
    {
        return await Fixture.HttpClient.PostAsJsonAsync(LocalizationsUrl, new CreateScientificPublicationLocalizationDto
        {
            EntityId = entityId,
            LanguageId = languageId,
            Title = title,
            Description = description
        });
    }

    private Task<LocalizationLanguage> GetEnglishAsync() =>
        Fixture.DbContext.LocalizationLanguages.AsNoTracking().FirstAsync(l => l.Code == "en");

    private async Task<ScientificPublication> AddPublicationAsync(Status status, long priority)
    {
        var item = new ScientificPublication
        {
            Title = $"Publication {priority}",
            Description = "Short description",
            ExternalUrl = $"https://example.com/{Guid.NewGuid():N}",
            Status = status,
            Priority = priority,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };

        await Fixture.DbContext.ScientificPublications.AddAsync(item);
        await Fixture.DbContext.SaveChangesAsync();
        Fixture.DbContext.ChangeTracker.Clear();
        return item;
    }
}

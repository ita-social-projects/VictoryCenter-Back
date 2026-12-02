using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using VictoryCenter.BLL.DTOs.Admin.Localization.MediaCoverageItems;
using VictoryCenter.BLL.DTOs.Admin.MediaCoverageItems;
using VictoryCenter.BLL.DTOs.Public.MediaCoverageItems;
using VictoryCenter.BLL.Enums;
using VictoryCenter.DAL.Entities;
using VictoryCenter.DAL.Entities.Localization;
using VictoryCenter.DAL.Enums;
using VictoryCenter.IntegrationTests.Utils;
using VictoryCenter.IntegrationTests.Utils.DbFixture;

namespace VictoryCenter.IntegrationTests.ControllerTests.MediaCoverageItems;

public class MediaCoverageItemLocalizationsControllerTests : BaseTestClass
{
    private const string ItemsUrl = "/api/MediaCoverageItems";
    private const string PublishedUrl = "/api/MediaCoverageItems/published";
    private const string LocalizationsUrl = "/api/MediaCoverageItemLocalizations";

    public MediaCoverageItemLocalizationsControllerTests(IntegrationTestDbFixture fixture)
        : base(fixture)
    {
    }

    [Fact]
    public async Task Create_ValidTranslation_ShouldBeReturnedByPublicEndpoint()
    {
        var item = await AddItemAsync();
        var language = await GetEnglishAsync();

        var response = await CreateTranslationAsync(item.Id, language.Id, "  English alt text  ");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var anonymousClient = Fixture.Factory.CreateClient();
        var items = await anonymousClient.GetFromJsonAsync<List<PublishedMediaCoverageItemDto>>(PublishedUrl);
        var localization = Assert.Single(Assert.Single(items!).Localizations);
        Assert.Equal("en", localization.Language.Code);
        Assert.Equal("English alt text", localization.AltText);
        Assert.Equal(TranslationStatus.Relevant, localization.TranslationStatus);
    }

    [Fact]
    public async Task Create_DuplicateTranslation_ShouldReturnBadRequest()
    {
        var item = await AddItemAsync();
        var language = await GetEnglishAsync();
        (await CreateTranslationAsync(item.Id, language.Id, "First")).EnsureSuccessStatusCode();

        var response = await CreateTranslationAsync(item.Id, language.Id, "Second");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Create_PrimaryLanguage_ShouldBeRejectedAndItemStaysInMissingFilter()
    {
        var item = await AddItemAsync();
        var primaryLanguage = await Fixture.DbContext.LocalizationLanguages.AsNoTracking().FirstAsync(l => l.Code == "uk");

        var response = await CreateTranslationAsync(item.Id, primaryLanguage.Id, "Ukrainian alt text");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.False(await Fixture.DbContext.MediaCoverageItemLocalizations.AnyAsync(l => l.EntityId == item.Id));
        var missing = await Fixture.HttpClient.GetFromJsonAsync<List<MediaCoverageItemDto>>(
            $"{ItemsUrl}?translationStatusFilter={TranslationStatusFilter.Missing}");
        Assert.Contains(missing!, i => i.Id == item.Id);
    }

    [Fact]
    public async Task Create_MissingItem_ShouldReturnNotFound()
    {
        var language = await GetEnglishAsync();

        var response = await CreateTranslationAsync(long.MaxValue, language.Id, "Alt");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Create_EmptyAltText_ShouldReturnBadRequest()
    {
        var item = await AddItemAsync();
        var language = await GetEnglishAsync();

        var response = await CreateTranslationAsync(item.Id, language.Id, "   ");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task UpdateItemAltText_ShouldMarkTranslationOutdated_AndUpdatingTranslationMakesItRelevant()
    {
        var item = await AddItemAsync();
        var language = await GetEnglishAsync();
        (await CreateTranslationAsync(item.Id, language.Id, "English alt text")).EnsureSuccessStatusCode();

        var updateItemResponse = await Fixture.HttpClient.PutAsJsonAsync($"{ItemsUrl}/{item.Id}", new UpdateMediaCoverageItemDto
        {
            ImageId = item.ImageId,
            ExternalUrl = item.ExternalUrl,
            AltText = "Changed source alt text",
            Status = Status.Published
        });

        Assert.Equal(HttpStatusCode.OK, updateItemResponse.StatusCode);
        var itemDto = await updateItemResponse.Content.ReadFromJsonAsync<MediaCoverageItemDto>();
        Assert.Equal(TranslationStatus.Outdated, Assert.Single(itemDto!.Localizations).TranslationStatus);

        var updateTranslationResponse = await Fixture.HttpClient.PutAsJsonAsync(
            $"{LocalizationsUrl}/{item.Id}/{language.Id}",
            new UpdateMediaCoverageItemLocalizationDto { AltText = "Updated English alt text" });

        Assert.Equal(HttpStatusCode.OK, updateTranslationResponse.StatusCode);
        var translation = await updateTranslationResponse.Content.ReadFromJsonAsync<MediaCoverageItemLocalizationDto>();
        Assert.Equal("Updated English alt text", translation!.AltText);
        Assert.Equal(TranslationStatus.Relevant, translation.TranslationStatus);
    }

    [Fact]
    public async Task GetByEntityId_ShouldReturnTranslations()
    {
        var item = await AddItemAsync();
        var language = await GetEnglishAsync();
        (await CreateTranslationAsync(item.Id, language.Id, "English alt text")).EnsureSuccessStatusCode();

        var translations = await Fixture.HttpClient.GetFromJsonAsync<List<MediaCoverageItemLocalizationDto>>(
            $"{LocalizationsUrl}/entityId/{item.Id}");

        Assert.Equal("English alt text", Assert.Single(translations!).AltText);
    }

    [Fact]
    public async Task Delete_ExistingTranslation_ShouldRemoveIt()
    {
        var item = await AddItemAsync();
        var language = await GetEnglishAsync();
        (await CreateTranslationAsync(item.Id, language.Id, "English alt text")).EnsureSuccessStatusCode();

        var response = await Fixture.HttpClient.DeleteAsync($"{LocalizationsUrl}/{item.Id}/{language.Id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.False(await Fixture.DbContext.MediaCoverageItemLocalizations.AnyAsync(l => l.EntityId == item.Id));
    }

    [Theory]
    [InlineData("GET", LocalizationsUrl + "/entityId/1")]
    [InlineData("POST", LocalizationsUrl)]
    [InlineData("PUT", LocalizationsUrl + "/1/1")]
    [InlineData("DELETE", LocalizationsUrl + "/1/1")]
    public async Task Endpoints_Anonymous_ShouldReturnUnauthorized(string method, string url)
    {
        using var anonymousClient = Fixture.Factory.CreateClient();
        using var request = new HttpRequestMessage(new HttpMethod(method), url)
        {
            Content = method is "POST" or "PUT" ? JsonContent.Create(new { }) : null
        };

        var response = await anonymousClient.SendAsync(request);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private Task<HttpResponseMessage> CreateTranslationAsync(long itemId, long languageId, string altText)
    {
        return Fixture.HttpClient.PostAsJsonAsync(LocalizationsUrl, new CreateMediaCoverageItemLocalizationDto
        {
            EntityId = itemId,
            LanguageId = languageId,
            AltText = altText
        });
    }

    private Task<LocalizationLanguage> GetEnglishAsync()
    {
        return Fixture.DbContext.LocalizationLanguages.AsNoTracking().FirstAsync(l => l.Code == "en");
    }

    private async Task<MediaCoverageItem> AddItemAsync()
    {
        var image = new Image { BlobName = $"media-coverage-{Guid.NewGuid():N}", MimeType = "image/png" };
        await Fixture.DbContext.Images.AddAsync(image);
        await Fixture.DbContext.SaveChangesAsync();

        var item = new MediaCoverageItem
        {
            ImageId = image.Id,
            ExternalUrl = $"https://example.com/{Guid.NewGuid():N}",
            AltText = "Outlet logo",
            Status = Status.Published,
            Priority = 1,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };

        await Fixture.DbContext.MediaCoverageItems.AddAsync(item);
        await Fixture.DbContext.SaveChangesAsync();
        Fixture.DbContext.ChangeTracker.Clear();
        return item;
    }
}

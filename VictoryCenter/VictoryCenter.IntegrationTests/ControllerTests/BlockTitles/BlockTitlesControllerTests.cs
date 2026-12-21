using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using VictoryCenter.BLL.DTOs.Admin.BlockTitles;
using VictoryCenter.BLL.DTOs.Public.BlockTitles;
using VictoryCenter.DAL.Entities;
using VictoryCenter.DAL.Entities.Localization;
using VictoryCenter.IntegrationTests.Utils;
using VictoryCenter.IntegrationTests.Utils.DbFixture;

namespace VictoryCenter.IntegrationTests.ControllerTests.BlockTitles;

public class BlockTitlesControllerTests : BaseTestClass
{
    private const string BaseUrl = "/api/BlockTitles";
    private const string PublicUrl = BaseUrl + "/public";
    private const string ReviewsKey = "publications-reviews";

    public BlockTitlesControllerTests(IntegrationTestDbFixture fixture)
        : base(fixture)
    {
    }

    [Fact]
    public async Task GetEndpoints_NoSavedTitles_ShouldReturnEmptyLists()
    {
        var adminTitles = await Fixture.HttpClient.GetFromJsonAsync<List<BlockTitleDto>>(BaseUrl);

        Assert.NotNull(adminTitles);
        Assert.Empty(adminTitles);
        Assert.Empty(await GetPublicTitlesAsync());
    }

    [Fact]
    public async Task GetPublic_SavedTitle_ShouldReturnBothLanguagesToAnonymousUser()
    {
        await AddReviewsTitleAsync();

        var title = Assert.Single(await GetPublicTitlesAsync());

        Assert.Equal(ReviewsKey, title.Key);
        Assert.Equal("Відгуки", title.Title);
        var localization = Assert.Single(title.Localizations);
        Assert.Equal("en", localization.Language.Code);
        Assert.Equal("Reviews", localization.Title);
    }

    [Fact]
    public async Task GetAll_SavedTitle_ShouldReturnItToAdmin()
    {
        var saved = await AddReviewsTitleAsync();

        var titles = await Fixture.HttpClient.GetFromJsonAsync<List<BlockTitleDto>>(BaseUrl);

        Assert.NotNull(titles);
        var title = Assert.Single(titles);
        Assert.Equal(saved.Id, title.Id);
        Assert.Equal(ReviewsKey, title.Key);
        Assert.Equal("Відгуки", title.Title);
        Assert.Equal("Reviews", Assert.Single(title.Localizations).Title);
    }

    [Fact]
    public async Task GetEndpoints_SeveralLocalizations_ShouldOrderThemByLanguageId()
    {
        var english = await Fixture.DbContext.LocalizationLanguages.SingleAsync(language => language.Code == "en");
        var german = new LocalizationLanguage { Code = "de", Name = "German" };
        var blockTitle = new BlockTitle { Key = ReviewsKey, Title = "Відгуки" };
        Fixture.DbContext.AddRange(german, blockTitle);
        await Fixture.DbContext.SaveChangesAsync();
        foreach (var languageId in new[] { german.Id, english.Id })
        {
            blockTitle.Localizations.Add(new BlockTitleLocalization { LanguageId = languageId, Title = "Title" });
            await Fixture.DbContext.SaveChangesAsync();
        }

        var adminTitles = await Fixture.HttpClient.GetFromJsonAsync<List<BlockTitleDto>>(BaseUrl);
        var publicTitles = await GetPublicTitlesAsync();

        long[] expectedLanguageIds = [english.Id, german.Id];
        Assert.True(english.Id < german.Id);
        Assert.Equal(
            expectedLanguageIds,
            Assert.Single(adminTitles!).Localizations.Select(localization => localization.Language.Id));
        Assert.Equal(
            expectedLanguageIds,
            Assert.Single(publicTitles).Localizations.Select(localization => localization.Language.Id));
    }

    [Fact]
    public async Task GetAll_Anonymous_ShouldReturnUnauthorized()
    {
        using var anonymousClient = Fixture.Factory.CreateClient();

        var response = await anonymousClient.GetAsync(BaseUrl);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Update_FirstSave_ShouldCreateTitleInBothLanguages()
    {
        var response = await PutAsync(ReviewsKey, "  <b>Відгуки</b>  ", " Reviews ");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var updated = await response.Content.ReadFromJsonAsync<BlockTitleDto>();
        Assert.NotNull(updated);
        Assert.True(updated.Id > 0);
        var title = Assert.Single(await GetPublicTitlesAsync());
        Assert.Equal(ReviewsKey, title.Key);
        Assert.Equal("<b>Відгуки</b>", title.Title);
        var localization = Assert.Single(title.Localizations);
        Assert.Equal("en", localization.Language.Code);
        Assert.Equal("Reviews", localization.Title);
    }

    [Fact]
    public async Task Update_SavedTitle_ShouldReplaceItWithoutDuplicates()
    {
        await AddReviewsTitleAsync();

        var response = await PutAsync(ReviewsKey, "Нова назва", "New title");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var title = Assert.Single(await GetPublicTitlesAsync());
        Assert.Equal("Нова назва", title.Title);
        Assert.Equal("New title", Assert.Single(title.Localizations).Title);
    }

    [Fact]
    public async Task Update_SavedTitleWithoutTranslation_ShouldAddTranslation()
    {
        Fixture.DbContext.BlockTitles.Add(new BlockTitle { Key = ReviewsKey, Title = "Відгуки" });
        await Fixture.DbContext.SaveChangesAsync();

        var response = await PutAsync(ReviewsKey, "Відгуки", "Reviews");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var title = Assert.Single(await GetPublicTitlesAsync());
        Assert.Equal("Reviews", Assert.Single(title.Localizations).Title);
    }

    [Theory]
    [InlineData("Нова назва", "Reviews")]
    [InlineData("Відгуки", "New title")]
    public async Task Update_TitleLoadedByAnotherRequest_ShouldRejectStaleSave(string title, string englishTitle)
    {
        var staleTitle = await AddReviewsTitleAsync();

        var response = await PutAsync(ReviewsKey, title, englishTitle);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        staleTitle.Title = "Застаріла назва";
        staleTitle.Version = Guid.NewGuid();
        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => Fixture.DbContext.SaveChangesAsync());

        var saved = Assert.Single(await GetPublicTitlesAsync());
        Assert.Equal(title, saved.Title);
        Assert.Equal(englishTitle, Assert.Single(saved.Localizations).Title);
    }

    [Theory]
    [InlineData("", "Reviews")]
    [InlineData("   ", "Reviews")]
    [InlineData("Відгуки", " ")]
    [InlineData("Перший\nДругий", "Reviews")]
    public async Task Update_InvalidTitle_ShouldReturnBadRequestWithoutSaving(string title, string englishTitle)
    {
        var response = await PutAsync(ReviewsKey, title, englishTitle);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty(await GetPublicTitlesAsync());
    }

    [Fact]
    public async Task Update_UnsupportedKey_ShouldReturnNotFoundWithoutSaving()
    {
        var response = await PutAsync("unknown-block", "Назва", "Title");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Empty(await GetPublicTitlesAsync());
    }

    [Fact]
    public async Task Update_Anonymous_ShouldReturnUnauthorized()
    {
        using var anonymousClient = Fixture.Factory.CreateClient();

        var response = await anonymousClient.PutAsJsonAsync(
            $"{BaseUrl}/{ReviewsKey}",
            new UpdateBlockTitleDto { Title = "Відгуки" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private async Task<HttpResponseMessage> PutAsync(string key, string title, string englishTitle)
    {
        var english = await Fixture.DbContext.LocalizationLanguages.SingleAsync(language => language.Code == "en");
        return await Fixture.HttpClient.PutAsJsonAsync($"{BaseUrl}/{key}", new UpdateBlockTitleDto
        {
            Title = title,
            Localizations = [new UpdateBlockTitleLocalizationDto { LanguageId = english.Id, Title = englishTitle }]
        });
    }

    private async Task<List<PublicBlockTitleDto>> GetPublicTitlesAsync()
    {
        using var anonymousClient = Fixture.Factory.CreateClient();
        return (await anonymousClient.GetFromJsonAsync<List<PublicBlockTitleDto>>(PublicUrl))!;
    }

    private async Task<BlockTitle> AddReviewsTitleAsync()
    {
        var english = await Fixture.DbContext.LocalizationLanguages.SingleAsync(language => language.Code == "en");
        var blockTitle = new BlockTitle
        {
            Key = ReviewsKey,
            Title = "Відгуки",
            Localizations = [new BlockTitleLocalization { LanguageId = english.Id, Title = "Reviews" }]
        };
        Fixture.DbContext.BlockTitles.Add(blockTitle);
        await Fixture.DbContext.SaveChangesAsync();
        return blockTitle;
    }
}

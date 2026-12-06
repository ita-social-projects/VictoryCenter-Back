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
    public async Task GetAll_Anonymous_ShouldReturnUnauthorized()
    {
        using var anonymousClient = Fixture.Factory.CreateClient();

        var response = await anonymousClient.GetAsync(BaseUrl);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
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

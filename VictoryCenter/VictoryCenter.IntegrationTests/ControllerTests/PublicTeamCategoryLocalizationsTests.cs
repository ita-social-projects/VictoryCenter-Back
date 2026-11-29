using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using VictoryCenter.BLL.DTOs.Admin.Localization.TeamCategories;
using VictoryCenter.DAL.Entities;
using VictoryCenter.DAL.Entities.Localization;
using VictoryCenter.DAL.Enums;
using VictoryCenter.IntegrationTests.Utils;
using VictoryCenter.IntegrationTests.Utils.DbFixture;

namespace VictoryCenter.IntegrationTests.ControllerTests;

public class PublicTeamCategoryLocalizationsTests : BaseTestClass
{
    private const string BaseUrl = "/api/TeamCategoryLocalizations";

    public PublicTeamCategoryLocalizationsTests(IntegrationTestDbFixture fixture)
        : base(fixture)
    {
    }

    [Fact]
    public async Task Reads_ApplyVisibilityAccordingToRoute()
    {
        var db = Fixture.DbContext;
        var language = await db.LocalizationLanguages.FirstAsync();
        var empty = new TeamCategory { Name = "Empty", Description = "Empty category" };
        var draft = new TeamCategory
        {
            Name = "Draft only",
            Description = "Draft-only category",
            TeamMembers = [new TeamMember { FullName = "Draft member", Status = Status.Draft }],
        };
        var published = new TeamCategory
        {
            Name = "Published",
            Description = "Category with a published member",
            TeamMembers =
            [
                new TeamMember { FullName = "Draft member", Status = Status.Draft, Priority = 1 },
                new TeamMember { FullName = "Published member", Status = Status.Published, Priority = 2 },
            ],
        };
        db.TeamCategoryLocalizations.AddRange(
            new TeamCategoryLocalization { Entity = empty, LanguageId = language.Id, Name = "Empty translation", Description = "Empty category" },
            new TeamCategoryLocalization { Entity = draft, LanguageId = language.Id, Name = "Draft translation", Description = "Draft-only category" },
            new TeamCategoryLocalization { Entity = published, LanguageId = language.Id, Name = "Published translation", Description = "Published category" });
        await db.SaveChangesAsync();

        using var client = Fixture.Factory.CreateClient();
        var emptyTranslations = await client.GetFromJsonAsync<TeamCategoryLocalizationDto[]>($"{BaseUrl}/entityId/{empty.Id}");
        var draftTranslations = await client.GetFromJsonAsync<TeamCategoryLocalizationDto[]>($"{BaseUrl}/entityId/{draft.Id}");
        var publishedTranslations = await client.GetFromJsonAsync<TeamCategoryLocalizationDto[]>($"{BaseUrl}/entityId/{published.Id}");
        var languageTranslations = await client.GetFromJsonAsync<TeamCategoryLocalizationDto[]>($"{BaseUrl}/languageId/{language.Id}");

        Assert.NotNull(draftTranslations);
        Assert.NotNull(publishedTranslations);
        Assert.NotNull(languageTranslations);
        Assert.NotNull(emptyTranslations);
        Assert.Empty(emptyTranslations);
        Assert.Empty(draftTranslations);
        Assert.Equal("Published translation", Assert.Single(publishedTranslations).Name);
        Assert.DoesNotContain(languageTranslations, translation => translation.EntityId == empty.Id || translation.EntityId == draft.Id);
        Assert.Contains(languageTranslations, translation => translation.EntityId == published.Id);

        var adminEntityUrl = $"{BaseUrl}/admin/entityId/{draft.Id}";
        var adminLanguageUrl = $"{BaseUrl}/admin/languageId/{language.Id}";
        using var anonymousEntityResponse = await client.GetAsync(adminEntityUrl);
        using var anonymousLanguageResponse = await client.GetAsync(adminLanguageUrl);
        Assert.Equal(HttpStatusCode.Unauthorized, anonymousEntityResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, anonymousLanguageResponse.StatusCode);

        var adminDraftTranslations = await Fixture.HttpClient.GetFromJsonAsync<TeamCategoryLocalizationDto[]>(adminEntityUrl);
        var adminLanguageTranslations = await Fixture.HttpClient.GetFromJsonAsync<TeamCategoryLocalizationDto[]>(adminLanguageUrl);
        Assert.NotNull(adminDraftTranslations);
        Assert.NotNull(adminLanguageTranslations);
        Assert.Equal(draft.Id, Assert.Single(adminDraftTranslations).EntityId);
        Assert.Contains(adminLanguageTranslations, translation => translation.EntityId == draft.Id);
    }
}

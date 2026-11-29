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
        await LocalizationReadAssertions.CheckAsync<TeamCategoryLocalizationDto>(
            client,
            Fixture.HttpClient,
            BaseUrl,
            language.Id,
            draft.Id,
            published.Id,
            translation => translation.EntityId,
            translation => translation.Name,
            empty.Id);
    }
}

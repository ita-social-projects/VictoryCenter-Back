using Microsoft.EntityFrameworkCore;
using VictoryCenter.BLL.DTOs.Admin.Localization.TeamMembers;
using VictoryCenter.DAL.Entities;
using VictoryCenter.DAL.Entities.Localization;
using VictoryCenter.DAL.Enums;
using VictoryCenter.IntegrationTests.Utils;
using VictoryCenter.IntegrationTests.Utils.DbFixture;

namespace VictoryCenter.IntegrationTests.ControllerTests;

public class PublicTeamMemberLocalizationsTests : BaseTestClass
{
    private const string BaseUrl = "/api/TeamMemberLocalizations";

    public PublicTeamMemberLocalizationsTests(IntegrationTestDbFixture fixture)
        : base(fixture)
    {
    }

    [Fact]
    public async Task Reads_ApplyVisibilityAccordingToRoute()
    {
        var db = Fixture.DbContext;
        var category = await db.TeamCategories.FirstAsync();
        var language = await db.LocalizationLanguages.FirstAsync();
        var draft = new TeamMember { CategoryId = category.Id, FullName = "Draft member", Status = Status.Draft };
        var published = new TeamMember { CategoryId = category.Id, FullName = "Published member", Status = Status.Published };
        db.TeamMemberLocalizations.AddRange(
            new TeamMemberLocalization { Entity = draft, LanguageId = language.Id, FullName = "Draft translation" },
            new TeamMemberLocalization { Entity = published, LanguageId = language.Id, FullName = "Published translation" });
        await db.SaveChangesAsync();

        using var client = Fixture.Factory.CreateClient();
        await LocalizationReadAssertions.CheckAsync<TeamMemberLocalizationDto>(
            client,
            Fixture.HttpClient,
            BaseUrl,
            language.Id,
            draft.Id,
            published.Id,
            translation => translation.EntityId,
            translation => translation.FullName);
    }
}

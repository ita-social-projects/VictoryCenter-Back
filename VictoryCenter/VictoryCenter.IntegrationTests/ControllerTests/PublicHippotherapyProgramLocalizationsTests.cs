using Microsoft.EntityFrameworkCore;
using VictoryCenter.BLL.DTOs.Admin.Localization.HippotherapyProgram;
using VictoryCenter.DAL.Entities;
using VictoryCenter.DAL.Entities.Localization;
using VictoryCenter.DAL.Enums;
using VictoryCenter.IntegrationTests.Utils;
using VictoryCenter.IntegrationTests.Utils.DbFixture;

namespace VictoryCenter.IntegrationTests.ControllerTests;

public class PublicHippotherapyProgramLocalizationsTests : BaseTestClass
{
    private const string BaseUrl = "/api/HippotherapyProgramLocalizations";

    public PublicHippotherapyProgramLocalizationsTests(IntegrationTestDbFixture fixture)
        : base(fixture)
    {
    }

    [Fact]
    public async Task Reads_ApplyVisibilityAccordingToRoute()
    {
        var db = Fixture.DbContext;
        var language = await db.LocalizationLanguages.FirstAsync();
        var draft = new HippotherapyProgram { Name = "Draft", Status = Status.Draft };
        var published = new HippotherapyProgram { Name = "Published", Status = Status.Published };
        db.HippotherapyProgramLocalizations.AddRange(
            new HippotherapyProgramLocalization { Entity = draft, LanguageId = language.Id, Name = "Draft translation" },
            new HippotherapyProgramLocalization { Entity = published, LanguageId = language.Id, Name = "Published translation" });
        await db.SaveChangesAsync();

        using var client = Fixture.Factory.CreateClient();
        await LocalizationReadAssertions.CheckAsync<HippotherapyProgramLocalizationDto>(
            client,
            Fixture.HttpClient,
            BaseUrl,
            language.Id,
            draft.Id,
            published.Id,
            translation => translation.EntityId,
            translation => translation.Name);
    }
}

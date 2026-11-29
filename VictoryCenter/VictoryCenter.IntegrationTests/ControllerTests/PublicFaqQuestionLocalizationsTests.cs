using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using VictoryCenter.BLL.DTOs.Admin.Localization.FaqQuestions;
using VictoryCenter.DAL.Entities;
using VictoryCenter.DAL.Entities.Localization;
using VictoryCenter.DAL.Enums;
using VictoryCenter.IntegrationTests.Utils;
using VictoryCenter.IntegrationTests.Utils.DbFixture;

namespace VictoryCenter.IntegrationTests.ControllerTests;

public class PublicFaqQuestionLocalizationsTests : BaseTestClass
{
    private const string BaseUrl = "/api/FaqQuestionLocalizations";

    public PublicFaqQuestionLocalizationsTests(IntegrationTestDbFixture fixture)
        : base(fixture)
    {
    }

    [Fact]
    public async Task Reads_ApplyVisibilityAccordingToRoute()
    {
        var db = Fixture.DbContext;
        var language = await db.LocalizationLanguages.FirstAsync();
        var draft = new FaqQuestion { QuestionText = "Draft", Status = Status.Draft };
        var published = new FaqQuestion { QuestionText = "Published", Status = Status.Published };
        db.FaqLocalizations.AddRange(
            new FaqQuestionLocalization { Entity = draft, LanguageId = language.Id, QuestionText = "Draft translation", AnswerText = "Translated answer" },
            new FaqQuestionLocalization { Entity = published, LanguageId = language.Id, QuestionText = "Published translation", AnswerText = "Translated answer" });
        await db.SaveChangesAsync();

        using var client = Fixture.Factory.CreateClient();
        var draftTranslations = await client.GetFromJsonAsync<FaqQuestionLocalizationDto[]>($"{BaseUrl}/entityId/{draft.Id}");
        var publishedTranslations = await client.GetFromJsonAsync<FaqQuestionLocalizationDto[]>($"{BaseUrl}/entityId/{published.Id}");
        var languageTranslations = await client.GetFromJsonAsync<FaqQuestionLocalizationDto[]>($"{BaseUrl}/languageId/{language.Id}");

        Assert.NotNull(draftTranslations);
        Assert.NotNull(publishedTranslations);
        Assert.NotNull(languageTranslations);
        Assert.Empty(draftTranslations);
        Assert.Equal("Published translation", Assert.Single(publishedTranslations).QuestionText);
        Assert.DoesNotContain(languageTranslations, translation => translation.EntityId == draft.Id);
        Assert.Contains(languageTranslations, translation => translation.EntityId == published.Id);

        var adminEntityUrl = $"{BaseUrl}/admin/entityId/{draft.Id}";
        var adminLanguageUrl = $"{BaseUrl}/admin/languageId/{language.Id}";
        using var anonymousEntityResponse = await client.GetAsync(adminEntityUrl);
        using var anonymousLanguageResponse = await client.GetAsync(adminLanguageUrl);
        Assert.Equal(HttpStatusCode.Unauthorized, anonymousEntityResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, anonymousLanguageResponse.StatusCode);

        var adminDraftTranslations = await Fixture.HttpClient.GetFromJsonAsync<FaqQuestionLocalizationDto[]>(adminEntityUrl);
        var adminLanguageTranslations = await Fixture.HttpClient.GetFromJsonAsync<FaqQuestionLocalizationDto[]>(adminLanguageUrl);
        Assert.NotNull(adminDraftTranslations);
        Assert.NotNull(adminLanguageTranslations);
        Assert.Equal(draft.Id, Assert.Single(adminDraftTranslations).EntityId);
        Assert.Contains(adminLanguageTranslations, translation => translation.EntityId == draft.Id);
    }
}

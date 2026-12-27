using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using VictoryCenter.BLL.DTOs.Public.ReportFundsExpenditures;
using VictoryCenter.DAL.Entities;
using VictoryCenter.IntegrationTests.Utils;
using VictoryCenter.IntegrationTests.Utils.DbFixture;

namespace VictoryCenter.IntegrationTests.ControllerTests.ReportFundsExpenditures.GetPublished;

public class GetPublishedReportFundsExpendituresTests : BaseTestClass
{
    private const string EndpointPath = "/api/ReportFundsExpenditures";

    public GetPublishedReportFundsExpendituresTests(IntegrationTestDbFixture fixture)
        : base(fixture)
    {
    }

    [Fact]
    public async Task GetPublished_WithStoredOutcomes_ShouldReturnThemAsEnteredWithExistingFields()
    {
        // Arrange
        Fixture.DbContext.ReportProgramOutcomes.Add(new ReportProgramOutcomes
        {
            Id = 1,
            EventsConductedCount = 0,
            AvgDistressBefore = 6.8m,
            AvgDistressAfter = 4.1m,
            DistressChangePercent = -39.7m,
            NpsPromotersPercent = 70m,
            NpsPassivesPercent = 20m,
            NpsDetractorsPercent = null,
            NpsScore = -15.5m,
            CreatedAt = DateTimeOffset.UtcNow
        });
        await Fixture.DbContext.SaveChangesAsync();

        var english = await Fixture.DbContext.LocalizationLanguages.FirstAsync(l => l.Code == "en");

        // Act
        var response = await Fixture.HttpClient.GetAsync(new Uri($"{EndpointPath}?languageId={english.Id}", UriKind.Relative));
        var content = JsonSerializer.Deserialize<PublishedReportFundsExpendituresDto>(
            await response.Content.ReadAsStringAsync(), JsonOptions);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(content);

        var outcomes = content!.Outcomes;
        Assert.Equal(0, outcomes.EventsConducted);
        Assert.Equal(6.8m, outcomes.Distress.Before);
        Assert.Equal(4.1m, outcomes.Distress.After);
        Assert.Equal(-39.7m, outcomes.Distress.ChangePercent);
        Assert.Equal(0m, outcomes.Distress.ScaleMin);
        Assert.Equal(10m, outcomes.Distress.ScaleMax);
        Assert.Equal(70m, outcomes.Nps.PromotersPercent);
        Assert.Equal(20m, outcomes.Nps.PassivesPercent);
        Assert.Null(outcomes.Nps.DetractorsPercent);
        Assert.Equal(-15.5m, outcomes.Nps.Score);

        Assert.NotNull(content.MediaSettings);
        Assert.NotNull(content.Settings);
        Assert.NotNull(content.Funding);
        Assert.NotNull(content.Expenses);
        Assert.NotNull(content.Programs);
    }

    [Fact]
    public async Task GetPublished_WithoutStoredOutcomes_ShouldReturnNullValues()
    {
        // Act
        var response = await Fixture.HttpClient.GetAsync(new Uri(EndpointPath, UriKind.Relative));
        var content = JsonSerializer.Deserialize<PublishedReportFundsExpendituresDto>(
            await response.Content.ReadAsStringAsync(), JsonOptions);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(content);
        Assert.Null(content!.Outcomes.EventsConducted);
        Assert.Null(content.Outcomes.Distress.Before);
        Assert.Null(content.Outcomes.Nps.Score);
    }
}

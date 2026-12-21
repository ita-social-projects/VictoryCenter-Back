using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using VictoryCenter.BLL.DTOs.Admin.ReportMediaSettings;
using VictoryCenter.DAL.Enums;
using VictoryCenter.IntegrationTests.Utils;
using VictoryCenter.IntegrationTests.Utils.DbFixture;
using ReportFundsExpendituresSettingsEntity = VictoryCenter.DAL.Entities.ReportFundsExpendituresSettings;

namespace VictoryCenter.IntegrationTests.ControllerTests.Report.UpdateReportMediaSettings;
public class UpdateReportMediaSettingsTests : BaseTestClass
{
    private readonly Uri _endpointUri = new("/api/Report/report", UriKind.Relative);

    public UpdateReportMediaSettingsTests(IntegrationTestDbFixture fixture)
        : base(fixture)
    {
    }

    [Fact]
    public async Task UpdateReportMediaSettings_WithValidData_ShouldReturnOkAndUpdateEntity()
    {
        // Arrange
        var image1 = await Fixture.DbContext.Images.OrderBy(i => i.Id).FirstAsync();
        var image2 = await Fixture.DbContext.Images.OrderByDescending(i => i.Id).FirstAsync();

        var updateDto = new UpdateReportMediaSettingsDto
        {
            CollectedFundsBlock = new UpdateCollectedFundsBlockDto
            {
                Title = "Оновлені зібрані кошти",
                TitleEn = "Updated funds",
                ImageId = image1.Id
            },
            ChangedLivesBlock = new UpdateChangedLivesBlockDto
            {
                Title = "Оновлені життя",
                TitleEn = "Updated lives",
                ChangedLives = 2500,
                ImageId = image2.Id
            }
        };

        var serializedDto = JsonSerializer.Serialize(updateDto);
        var content = new StringContent(serializedDto, Encoding.UTF8, "application/json");

        // Act
        var response = await Fixture.HttpClient.PutAsync(_endpointUri, content);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        Fixture.DbContext.ChangeTracker.Clear();

        var collectedFundsEntity = await Fixture.DbContext.CollectedFundsBlocks.FirstAsync();
        var changedLivesEntity = await Fixture.DbContext.ChangedLivesBlocks.FirstAsync();

        Assert.Equal(updateDto.CollectedFundsBlock.Title, collectedFundsEntity.Title);
        Assert.Equal(updateDto.CollectedFundsBlock.TitleEn, collectedFundsEntity.TitleEn);
        Assert.Equal(updateDto.CollectedFundsBlock.ImageId, collectedFundsEntity.ImageId);

        Assert.Equal(updateDto.ChangedLivesBlock.Title, changedLivesEntity.Title);
        Assert.Equal(updateDto.ChangedLivesBlock.TitleEn, changedLivesEntity.TitleEn);
        Assert.Equal(updateDto.ChangedLivesBlock.ChangedLives, changedLivesEntity.ChangedLivesCount);
        Assert.Equal(updateDto.ChangedLivesBlock.ImageId, changedLivesEntity.ImageId);
    }

    [Fact]
    public async Task UpdateReportMediaSettings_WithValidData_ShouldNotMarkFundsReportAsUnpublished()
    {
        // Arrange
        var settings = await Fixture.DbContext.ReportFundsExpendituresSettings.FirstOrDefaultAsync();
        if (settings is null)
        {
            settings = new ReportFundsExpendituresSettingsEntity
            {
                ExchangeRate = 40m,
                ProgramExpendituresReportingYear = DateTimeOffset.UtcNow.Year,
                CreatedAt = DateTimeOffset.UtcNow
            };
            Fixture.DbContext.ReportFundsExpendituresSettings.Add(settings);
        }

        var originalHasUnpublishedChanges = settings.HasUnpublishedChanges;
        settings.HasUnpublishedChanges = false;
        await Fixture.DbContext.SaveChangesAsync();

        var image = await Fixture.DbContext.Images.OrderBy(i => i.Id).FirstAsync();

        var updateDto = new UpdateReportMediaSettingsDto
        {
            CollectedFundsBlock = new UpdateCollectedFundsBlockDto
            {
                Title = "Оновлені зібрані кошти",
                TitleEn = "Updated funds",
                ImageId = image.Id
            },
            ChangedLivesBlock = new UpdateChangedLivesBlockDto
            {
                Title = "Оновлені життя",
                TitleEn = "Updated lives",
                ChangedLives = 2500,
                ImageId = image.Id
            },
            ProgramOutcomes = new ProgramOutcomesDto { EventsConductedCount = 10, NpsScore = 60m }
        };

        var serializedDto = JsonSerializer.Serialize(updateDto);
        var content = new StringContent(serializedDto, Encoding.UTF8, "application/json");

        try
        {
            // Act
            var response = await Fixture.HttpClient.PutAsync(_endpointUri, content);

            // Assert
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            Fixture.DbContext.ChangeTracker.Clear();

            var settingsAfterUpdate = await Fixture.DbContext.ReportFundsExpendituresSettings
                .SingleAsync(s => s.Id == settings.Id);

            Assert.False(settingsAfterUpdate.HasUnpublishedChanges);
        }
        finally
        {
            Fixture.DbContext.ChangeTracker.Clear();
            var settingsToRestore = await Fixture.DbContext.ReportFundsExpendituresSettings
                .SingleAsync(s => s.Id == settings.Id);
            settingsToRestore.HasUnpublishedChanges = originalHasUnpublishedChanges;
            await Fixture.DbContext.SaveChangesAsync();
        }
    }

    [Fact]
    public async Task UpdateReportMediaSettings_WithProgramOutcomes_ShouldPersistValuesAsEnteredAndReturnThemOnGet()
    {
        // Arrange
        var outcomes = new ProgramOutcomesDto
        {
            EventsConductedCount = 0,
            AvgDistressBefore = 6.8m,
            AvgDistressAfter = 4.1m,
            DistressChangePercent = -39.7m,
            NpsPromotersPercent = 70m,
            NpsPassivesPercent = 20m,
            NpsDetractorsPercent = null,
            NpsScore = -15.5m
        };

        var updateDto = await CreateValidUpdateDtoAsync() with { ProgramOutcomes = outcomes };

        // Act
        var putResponse = await Fixture.HttpClient.PutAsync(_endpointUri, ToJsonContent(updateDto));
        var getResponse = await Fixture.HttpClient.GetAsync(_endpointUri);
        var getContent = JsonSerializer.Deserialize<ReportMediaSettingsDto>(
            await getResponse.Content.ReadAsStringAsync(), JsonOptions);

        // Assert
        Assert.Equal(HttpStatusCode.OK, putResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
        Assert.Equal(outcomes, getContent!.ProgramOutcomes);

        Fixture.DbContext.ChangeTracker.Clear();
        var entity = await Fixture.DbContext.ReportProgramOutcomes.SingleAsync();
        Assert.Equal(1, entity.Id);
        Assert.Equal(0, entity.EventsConductedCount);
        Assert.Null(entity.NpsDetractorsPercent);
    }

    [Fact]
    public async Task UpdateReportMediaSettings_WithoutProgramOutcomes_ShouldKeepStoredOutcomes()
    {
        // Arrange
        var outcomes = new ProgramOutcomesDto { EventsConductedCount = 34, NpsScore = 60m };
        var baseDto = await CreateValidUpdateDtoAsync();
        await Fixture.HttpClient.PutAsync(_endpointUri, ToJsonContent(baseDto with { ProgramOutcomes = outcomes }));

        // Act
        var response = await Fixture.HttpClient.PutAsync(_endpointUri, ToJsonContent(baseDto));

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        Fixture.DbContext.ChangeTracker.Clear();
        var entity = await Fixture.DbContext.ReportProgramOutcomes.SingleAsync();
        Assert.Equal(34, entity.EventsConductedCount);
        Assert.Equal(60m, entity.NpsScore);
    }

    [Fact]
    public async Task UpdateReportMediaSettings_WithNonExistentImageId_ShouldReturnNotFound()
    {
        // Arrange
        // Get the maximum existing image ID and use a non-existent ID
        var maxImageId = await Fixture.DbContext.Images.MaxAsync(i => (long?)i.Id) ?? 0;
        var nonExistentImageId = maxImageId + 1000; // Use a large non-existent ID

        var updateDto = new UpdateReportMediaSettingsDto
        {
            CollectedFundsBlock = new UpdateCollectedFundsBlockDto
            {
                Title = "Зібрані кошти",
                TitleEn = "Funds Title En",
                ImageId = nonExistentImageId
            },
            ChangedLivesBlock = new UpdateChangedLivesBlockDto
            {
                Title = "Змінені життя",
                TitleEn = "Lives Title En",
                ChangedLives = 100,
                ImageId = nonExistentImageId
            }
        };

        var serializedDto = JsonSerializer.Serialize(updateDto);
        var content = new StringContent(serializedDto, Encoding.UTF8, "application/json");

        // Act
        var response = await Fixture.HttpClient.PutAsync(_endpointUri, content);

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task UpdateReportMediaSettings_WithEmptyTitle_ShouldReturnBadRequest()
    {
        // Arrange
        var image = await Fixture.DbContext.Images.FirstAsync();

        var updateDto = new UpdateReportMediaSettingsDto
        {
            CollectedFundsBlock = new UpdateCollectedFundsBlockDto
            {
                Title = "",
                TitleEn = "Valid Title",
                ImageId = image.Id
            },
            ChangedLivesBlock = new UpdateChangedLivesBlockDto
            {
                Title = "Дійсна назва",
                TitleEn = "Valid Title",
                ChangedLives = 100,
                ImageId = image.Id
            }
        };

        var serializedDto = JsonSerializer.Serialize(updateDto);
        var content = new StringContent(serializedDto, Encoding.UTF8, "application/json");

        // Act
        var response = await Fixture.HttpClient.PutAsync(_endpointUri, content);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task UpdateReportMediaSettings_WithProgramOutcomes_ShouldNotSyncRaisedFundsMetric()
    {
        // Arrange
        // The sync would overwrite this value with the income total, so it only survives if no sync runs.
        const int sentinelValue = 123456;
        var raisedMetric = await Fixture.DbContext.Metrics.SingleAsync(m => m.Kind == MetricKind.RaisedFunds);
        raisedMetric.IsAutoSynced = true;
        raisedMetric.Value = sentinelValue;
        await Fixture.DbContext.SaveChangesAsync();

        var updateDto = await CreateValidUpdateDtoAsync() with
        {
            ProgramOutcomes = new ProgramOutcomesDto { EventsConductedCount = 10, NpsScore = 60m }
        };

        // Act
        var response = await Fixture.HttpClient.PutAsync(_endpointUri, ToJsonContent(updateDto));

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        Fixture.DbContext.ChangeTracker.Clear();
        var metricAfter = await Fixture.DbContext.Metrics.SingleAsync(m => m.Id == raisedMetric.Id);
        Assert.Equal(sentinelValue, metricAfter.Value);
    }

    [Fact]
    public async Task UpdateReportMediaSettings_WithOutOfRangeOutcome_ShouldReturnBadRequestAndNotPersist()
    {
        // Arrange
        var updateDto = await CreateValidUpdateDtoAsync() with
        {
            ProgramOutcomes = new ProgramOutcomesDto { EventsConductedCount = 10, NpsScore = 150m }
        };

        // Act
        var response = await Fixture.HttpClient.PutAsync(_endpointUri, ToJsonContent(updateDto));

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        Fixture.DbContext.ChangeTracker.Clear();
        Assert.False(await Fixture.DbContext.ReportProgramOutcomes.AnyAsync());
    }

    private async Task<UpdateReportMediaSettingsDto> CreateValidUpdateDtoAsync()
    {
        var image1 = await Fixture.DbContext.Images.OrderBy(i => i.Id).FirstAsync();
        var image2 = await Fixture.DbContext.Images.OrderByDescending(i => i.Id).FirstAsync();

        return new UpdateReportMediaSettingsDto
        {
            CollectedFundsBlock = new UpdateCollectedFundsBlockDto
            {
                Title = "Оновлені зібрані кошти",
                TitleEn = "Updated funds",
                ImageId = image1.Id
            },
            ChangedLivesBlock = new UpdateChangedLivesBlockDto
            {
                Title = "Оновлені життя",
                TitleEn = "Updated lives",
                ChangedLives = 2500,
                ImageId = image2.Id
            }
        };
    }

    private static StringContent ToJsonContent(UpdateReportMediaSettingsDto dto) =>
        new(JsonSerializer.Serialize(dto), Encoding.UTF8, "application/json");
}

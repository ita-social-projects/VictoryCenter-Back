using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using VictoryCenter.BLL.DTOs.Admin.ReportFundsExpendituresRecords;
using VictoryCenter.DAL.Enums;
using VictoryCenter.IntegrationTests.Utils;
using VictoryCenter.IntegrationTests.Utils.DbFixture;

namespace VictoryCenter.IntegrationTests.ControllerTests.ReportFundsExpendituresRecords;

public sealed class ContentLockTests : BaseTestClass
{
    public ContentLockTests(IntegrationTestDbFixture fixture)
        : base(fixture)
    {
    }

    [Fact]
    public async Task BatchSave_WithoutReportAggregateLock_ReturnsLocked()
    {
        var recordCount = await Fixture.DbContext.ReportFundsExpendituresRecords.CountAsync();
        var category = await Fixture.DbContext.ReportFundsExpendituresCategories.FirstAsync();
        using var clientWithoutLock = Fixture.Factory.CreateClient();
        clientWithoutLock.DefaultRequestHeaders.Authorization = Fixture.HttpClient.DefaultRequestHeaders.Authorization;

        var response = await clientWithoutLock.PostAsJsonAsync(
            "/api/ReportFundsExpendituresRecords/batch-save",
            new BatchSaveReportFundsExpendituresRecordsDto
            {
                RecordsToCreate =
                [
                    new CreateReportFundsExpendituresRecordDto
                    {
                        CategoryId = category.Id,
                        Type = category.Type,
                        Amount = 25,
                        Currency = ReportFundsExpendituresCurrency.Uah,
                        ReportingYear = 2026,
                    },
                    new CreateReportFundsExpendituresRecordDto
                    {
                        CategoryId = category.Id,
                        Type = category.Type,
                        Amount = 50,
                        Currency = ReportFundsExpendituresCurrency.Usd,
                        ReportingYear = 2025,
                    },
                ],
            });

        Assert.Equal(HttpStatusCode.Locked, response.StatusCode);
        Assert.Equal("true", response.Headers.GetValues("X-Content-Lock-Enforced").Single());
        Fixture.DbContext.ChangeTracker.Clear();
        Assert.Equal(recordCount, await Fixture.DbContext.ReportFundsExpendituresRecords.CountAsync());
    }
}

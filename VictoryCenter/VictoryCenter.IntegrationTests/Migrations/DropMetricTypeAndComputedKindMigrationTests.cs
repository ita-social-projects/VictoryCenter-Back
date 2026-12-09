using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using VictoryCenter.DAL.Data;
using VictoryCenter.DAL.Entities;
using VictoryCenter.DAL.Enums;
using VictoryCenter.IntegrationTests.StorageLifecycle;

namespace VictoryCenter.IntegrationTests.Migrations;

public class DropMetricTypeAndComputedKindMigrationTests : IAsyncLifetime
{
    private const string DatabasePrefix = "VictoryCenter_DropMetricTypeMigrationTests_";
    private const string PreviousMigration = "_StoreMetricKindInKindValue";
    private const string TargetMigration = "_DropMetricTypeAndComputedKind";

    // Values of the legacy Type column.
    private const int Partners = 0;
    private const int Raised = 2;
    private const int TherapyHours = 3;

    private const int Standard = (int)MetricKind.Standard;
    private const int RaisedFunds = (int)MetricKind.RaisedFunds;

    private readonly string _databaseName = DatabasePrefix + Guid.NewGuid().ToString("N");
    private DbContextOptions<VictoryCenterDbContext> _databaseOptions = null!;
    private string _previous = null!;
    private string _target = null!;

    public async Task InitializeAsync()
    {
        var connectionString = new SqlConnectionStringBuilder(Environment.GetEnvironmentVariable(StorageSqlServerFactAttribute.ConnectionVariable))
        {
            InitialCatalog = _databaseName,
            ConnectTimeout = 10
        }.ConnectionString;
        _databaseOptions = new DbContextOptionsBuilder<VictoryCenterDbContext>()
            .UseSqlServer(connectionString, sql => sql.MigrationsHistoryTable("__EFMigrationsHistory", "entity_framework"))
            .Options;

        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(StorageSqlServerFactAttribute.ConnectionVariable)))
        {
            return;
        }

        await using var context = Context();
        var migrations = context.Database.GetMigrations().ToArray();
        _previous = migrations.Single(migration => migration.EndsWith(PreviousMigration, StringComparison.Ordinal));
        _target = migrations.Single(migration => migration.EndsWith(TargetMigration, StringComparison.Ordinal));
        await context.GetService<IMigrator>().MigrateAsync(_previous);
    }

    [StorageSqlServerFact]
    public async Task Up_DropsTypeAndKindAndKeepsKindValues()
    {
        var ids = await SeedStatisticAsync((TherapyHours, Standard), (Raised, RaisedFunds), (Partners, RaisedFunds), (Raised, Standard));

        await MigrateAsync(_target);

        Assert.Equal(["KindValue"], await GetKindColumnsAsync());
        Assert.Equal(new[] { Standard, RaisedFunds, RaisedFunds, Standard }, await GetKindValuesAsync(ids));
    }

    [StorageSqlServerFact]
    public async Task UpAndDown_PreserveMetricDataAndLocalizations()
    {
        var ids = await SeedStatisticAsync((TherapyHours, Standard), (Raised, RaisedFunds), (Partners, Standard), (Partners, RaisedFunds));
        await SetNonDefaultMetricDataAsync(ids);
        var before = await SnapshotAsync();
        Assert.Equal(8, before.Length); // 4 metrics and 4 localizations, so the comparison cannot pass vacuously.

        await MigrateAsync(_target);
        var afterUp = await SnapshotAsync();

        await MigrateAsync(_previous);
        var afterDown = await SnapshotAsync();

        Assert.Equal(before, afterUp);
        Assert.Equal(before, afterDown);
        Assert.Equal(["Kind", "KindValue", "Type"], await GetKindColumnsAsync());

        await using var context = Context();
        var mismatches = await context.Database
            .SqlQueryRaw<int>("SELECT COUNT(*) AS Value FROM Metrics WHERE Type <> 0 OR Kind <> KindValue")
            .ToListAsync();
        Assert.Equal(0, mismatches.Single());
    }

    [StorageSqlServerFact]
    public async Task CurrentModel_ReadsAndInsertsMetricsAfterUp()
    {
        // The #5095 backend has the same Metric mapping, so this also covers rolling back to its image.
        var ids = await SeedStatisticAsync((Partners, Standard), (Partners, RaisedFunds));
        var statisticId = await GetStatisticIdAsync(ids[0]);
        await MigrateAsync(_target);

        long insertedId;
        await using (var context = Context())
        {
            var metrics = await context.Metrics.Where(m => m.StatisticId == statisticId).OrderBy(m => m.Priority).ToListAsync();
            Assert.Equal([MetricKind.Standard, MetricKind.RaisedFunds], metrics.Select(m => m.Kind));

            metrics[0].Value = 777;
            var metric = new Metric
            {
                StatisticId = statisticId,
                Name = "Inserted by current backend",
                Kind = MetricKind.RaisedFunds,
                Priority = 10,
                CreatedAt = DateTimeOffset.UtcNow,
            };
            context.Metrics.Add(metric);
            await context.SaveChangesAsync();
            insertedId = metric.Id;
        }

        Assert.Equal(new[] { RaisedFunds }, await GetKindValuesAsync([insertedId]));
        await using var verify = Context();
        Assert.Equal(777, (await verify.Metrics.AsNoTracking().SingleAsync(m => m.Id == ids[0])).Value);
    }

    public async Task DisposeAsync()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(StorageSqlServerFactAttribute.ConnectionVariable)))
        {
            return;
        }

        await using var context = Context();
        var target = new SqlConnectionStringBuilder(context.Database.GetConnectionString());
        if (target.InitialCatalog != _databaseName || !_databaseName.StartsWith(DatabasePrefix, StringComparison.Ordinal))
        {
            throw new InvalidOperationException("Refusing to delete a database outside the generated test database name.");
        }

        await context.Database.EnsureDeletedAsync();
    }

    private VictoryCenterDbContext Context() => new(_databaseOptions);

    private async Task MigrateAsync(string migration)
    {
        await using var context = Context();
        await context.GetService<IMigrator>().MigrateAsync(migration);
    }

    private async Task<long[]> SeedStatisticAsync(params (int Type, int KindValue)[] metricsInPriorityOrder)
    {
        await using var context = Context();
        var mainPageId = await InsertAsync(
            context,
            "INSERT INTO MainPages (Title, Description, CreatedAt) OUTPUT INSERTED.Id AS Value VALUES (N'Main', N'Description', SYSDATETIMEOFFSET())");
        var statisticId = await InsertAsync(
            context,
            "INSERT INTO ImpactStatistics (MainPageId, Title, CreatedAt) OUTPUT INSERTED.Id AS Value VALUES ({0}, N'Impact', SYSDATETIMEOFFSET())",
            mainPageId);

        var ids = new long[metricsInPriorityOrder.Length];
        for (var i = 0; i < metricsInPriorityOrder.Length; i++)
        {
            ids[i] = await InsertAsync(
                context,
                "INSERT INTO Metrics (StatisticId, Name, Value, Type, KindValue, Priority, CreatedAt) OUTPUT INSERTED.Id AS Value VALUES ({0}, {1}, {2}, {3}, {4}, {5}, SYSDATETIMEOFFSET())",
                statisticId,
                $"Metric {i}",
                i,
                metricsInPriorityOrder[i].Type,
                metricsInPriorityOrder[i].KindValue,
                (long)(i + 1));
        }

        return ids;
    }

    private async Task SetNonDefaultMetricDataAsync(long[] ids)
    {
        await using var context = Context();
        var languageId = await InsertAsync(
            context,
            "INSERT INTO LocalizationLanguages (Code, Name, CreatedAt) OUTPUT INSERTED.Id AS Value VALUES (N'zz', N'Test language', SYSDATETIMEOFFSET())");

        for (var i = 0; i < ids.Length; i++)
        {
            await context.Database.ExecuteSqlRawAsync(
                "UPDATE Metrics SET Value = {0}, Prefix = {1}, Priority = {2}, IsHidden = {3}, IsAutoSynced = {4} WHERE Id = {5}",
                1000 + (i * 37),
                (i % 2) + 1,
                (long)(40 - (i * 9)),
                i == 0,
                i == 1,
                ids[i]);
            await context.Database.ExecuteSqlRawAsync(
                "INSERT INTO MetricLocalizations (EntityId, LanguageId, Name, Value, TranslationStatus, CreatedAt) VALUES ({0}, {1}, {2}, {3}, {4}, SYSDATETIMEOFFSET())",
                ids[i],
                languageId,
                $"Translated metric {i}",
                $"{1000 + (i * 37)} translated",
                i % 3);
        }
    }

    // Every metric column that exists both before and after Up.
    private async Task<string[]> SnapshotAsync()
    {
        await using var context = Context();
        var metrics = await context.Database.SqlQueryRaw<string>(
            """
            SELECT CONCAT_WS('|', Id, StatisticId, Name, Value, KindValue, COALESCE(CAST(Prefix AS nvarchar(10)), N'null'),
                Priority, IsHidden, IsAutoSynced, CONVERT(nvarchar(40), CreatedAt, 127)) AS Value
            FROM Metrics
            """).ToListAsync();
        var localizations = await context.Database.SqlQueryRaw<string>(
            """
            SELECT CONCAT_WS('|', EntityId, LanguageId, Name, COALESCE(Value, N'null'), TranslationStatus,
                CONVERT(nvarchar(40), CreatedAt, 127)) AS Value
            FROM MetricLocalizations
            """).ToListAsync();

        return [.. metrics.Order(StringComparer.Ordinal), .. localizations.Order(StringComparer.Ordinal).Select(l => "loc|" + l)];
    }

    private static async Task<long> InsertAsync(VictoryCenterDbContext context, string sql, params object[] parameters)
    {
        var rows = await context.Database.SqlQueryRaw<long>(sql, parameters).ToListAsync();
        return rows.Single();
    }

    private async Task<long> GetStatisticIdAsync(long metricId)
    {
        await using var context = Context();
        return (await context.Database
            .SqlQueryRaw<long>("SELECT StatisticId AS Value FROM Metrics WHERE Id = {0}", metricId)
            .ToListAsync()).Single();
    }

    private async Task<int[]> GetKindValuesAsync(long[] ids)
    {
        await using var context = Context();
        var values = new int[ids.Length];
        for (var i = 0; i < ids.Length; i++)
        {
            values[i] = (await context.Database
                .SqlQueryRaw<int>("SELECT KindValue AS Value FROM Metrics WHERE Id = {0}", ids[i])
                .ToListAsync()).Single();
        }

        return values;
    }

    private async Task<string[]> GetKindColumnsAsync()
    {
        await using var context = Context();
        var columns = await context.Database
            .SqlQueryRaw<string>("SELECT name AS Value FROM sys.columns WHERE object_id = OBJECT_ID(N'Metrics') AND name IN (N'Kind', N'KindValue', N'Type')")
            .ToListAsync();
        return [.. columns.Order(StringComparer.Ordinal)];
    }
}

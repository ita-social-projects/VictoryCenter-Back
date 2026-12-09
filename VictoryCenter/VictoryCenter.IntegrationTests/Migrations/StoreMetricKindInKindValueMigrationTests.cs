using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using VictoryCenter.DAL.Data;
using VictoryCenter.DAL.Entities;
using VictoryCenter.DAL.Enums;
using VictoryCenter.IntegrationTests.StorageLifecycle;

namespace VictoryCenter.IntegrationTests.Migrations;

public class StoreMetricKindInKindValueMigrationTests : IAsyncLifetime
{
    private const string DatabasePrefix = "VictoryCenter_MetricKindInKindValueMigrationTests_";
    private const string PreviousMigration = "_AddMetricKindValue";
    private const string TargetMigration = "_StoreMetricKindInKindValue";

    // Values of the legacy Type column.
    private const int Partners = 0;
    private const int Programs = 1;
    private const int Raised = 2;
    private const int TherapyHours = 3;

    private readonly string _databaseName = DatabasePrefix + Guid.NewGuid().ToString("N");
    private string _connectionString = null!;
    private DbContextOptions<VictoryCenterDbContext> _databaseOptions = null!;
    private string _previous = null!;
    private string _target = null!;

    public async Task InitializeAsync()
    {
        _connectionString = new SqlConnectionStringBuilder(Environment.GetEnvironmentVariable(StorageSqlServerFactAttribute.ConnectionVariable))
        {
            InitialCatalog = _databaseName,
            ConnectTimeout = 10
        }.ConnectionString;
        _databaseOptions = new DbContextOptionsBuilder<VictoryCenterDbContext>()
            .UseSqlServer(_connectionString, sql => sql.MigrationsHistoryTable("__EFMigrationsHistory", "entity_framework"))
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
    public async Task Up_FillsKindValueAndKeepsKinds()
    {
        // Metrics from before #5094 (kind from Type) and one created by the #5094 backend (kind in KindValue).
        var ids = await SeedStatisticAsync(
            (TherapyHours, null),
            (Raised, null),
            (Partners, null),
            (Programs, null),
            (Partners, (int)MetricKind.RaisedFunds));

        await MigrateAsync(_target);

        Assert.Equal(new int?[] { 0, 1, 0, 0, 1 }, await GetValuesAsync("KindValue", ids));
        Assert.Equal(new int?[] { 0, 1, 0, 0, 1 }, await GetValuesAsync("Kind", ids));
        Assert.Equal(new int?[] { TherapyHours, Raised, Partners, Programs, Partners }, await GetValuesAsync("Type", ids));
        Assert.False(await IsKindValueNullableAsync());
    }

    [StorageSqlServerFact]
    public async Task UpAndDown_PreserveMetricDataAndLocalizations()
    {
        var ids = await SeedStatisticAsync(
            (TherapyHours, null),
            (Raised, null),
            (Partners, null),
            (Partners, (int)MetricKind.RaisedFunds));
        await SetNonDefaultMetricDataAsync(ids);
        var before = await SnapshotAsync();
        Assert.Equal(8, before.Length); // 4 metrics and 4 localizations, so the comparison cannot pass vacuously.

        await MigrateAsync(_target);
        var afterUp = await SnapshotAsync();

        await MigrateAsync(_previous);
        var afterDown = await SnapshotAsync();

        Assert.Equal(before, afterUp);
        Assert.Equal(before, afterDown);
        Assert.True(await IsKindValueNullableAsync());
    }

    [StorageSqlServerFact]
    public async Task CurrentModel_ReadsAndInsertsMetricsAfterUp()
    {
        var ids = await SeedStatisticAsync((Partners, null), (Raised, null));
        var statisticId = await GetStatisticIdAsync(ids[0]);
        await MigrateAsync(_target);

        long insertedId;
        await using (var context = Context())
        {
            var metrics = await context.Metrics.Where(m => m.StatisticId == statisticId).OrderBy(m => m.Priority).ToListAsync();
            Assert.Equal([MetricKind.Standard, MetricKind.RaisedFunds], metrics.Select(m => m.Kind));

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

        Assert.Equal(new int?[] { 1 }, await GetValuesAsync("KindValue", [insertedId]));
        Assert.Equal(new int?[] { 1 }, await GetValuesAsync("Kind", [insertedId]));
        Assert.Equal(new int?[] { 0 }, await GetValuesAsync("Type", [insertedId]));
    }

    [StorageSqlServerFact]
    public async Task PreviousBackendModel_KeepsMetricCompositionAfterUp()
    {
        // A block missing its Raised Funds metric: two metrics from before #5094 and one created by #5094.
        var ids = await SeedStatisticAsync((Partners, null), (Programs, null), (Partners, (int)MetricKind.Standard));
        var statisticId = await GetStatisticIdAsync(ids[0]);
        await MigrateAsync(_target);

        // The #5094 backend sets KindValue on the metrics it inserts.
        await using (var previous = PreviousContext())
        {
            var metrics = await previous.Metrics.Where(m => m.StatisticId == statisticId).OrderBy(m => m.Priority).ToListAsync();
            Assert.All(metrics, metric => Assert.Equal(MetricKind.Standard, metric.Kind));

            metrics[0].Value = 777;
            var inserted = new PreviousMetric
            {
                StatisticId = statisticId,
                Name = "Inserted by previous backend",
                Value = 5,
                Priority = 20,
                CreatedAt = DateTimeOffset.UtcNow,
            };
            previous.Metrics.Add(inserted);
            previous.Entry(inserted).Property(PreviousMetricsContext.KindValue).CurrentValue = (int)MetricKind.RaisedFunds;
            await previous.SaveChangesAsync();
            Assert.Equal(MetricKind.RaisedFunds, inserted.Kind);
        }

        await using var context = Context();
        var stored = await context.Metrics.AsNoTracking()
            .Where(m => m.StatisticId == statisticId)
            .OrderBy(m => m.Priority)
            .ToListAsync();
        Assert.Equal(
            [MetricKind.Standard, MetricKind.Standard, MetricKind.Standard, MetricKind.RaisedFunds],
            stored.Select(m => m.Kind));
        Assert.Equal(777, stored[0].Value);
        Assert.Equal("Inserted by previous backend", stored[3].Name);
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

    private PreviousMetricsContext PreviousContext() =>
        new(new DbContextOptionsBuilder<PreviousMetricsContext>().UseSqlServer(_connectionString).Options);

    private async Task MigrateAsync(string migration)
    {
        await using var context = Context();
        await context.GetService<IMigrator>().MigrateAsync(migration);
    }

    private async Task<long[]> SeedStatisticAsync(params (int Type, int? KindValue)[] metricsInPriorityOrder)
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
                metricsInPriorityOrder[i].KindValue is { } kindValue ? kindValue : DBNull.Value,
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

    // Every metric column except KindValue, which Up fills; the computed Kind shows that every kind is kept.
    private async Task<string[]> SnapshotAsync()
    {
        await using var context = Context();
        var metrics = await context.Database.SqlQueryRaw<string>(
            """
            SELECT CONCAT_WS('|', Id, StatisticId, Name, Value, Type, Kind, COALESCE(CAST(Prefix AS nvarchar(10)), N'null'),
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

    private async Task<int?[]> GetValuesAsync(string column, long[] ids)
    {
        var sql = column switch
        {
            "Kind" => "SELECT Kind AS Value FROM Metrics WHERE Id = {0}",
            "KindValue" => "SELECT KindValue AS Value FROM Metrics WHERE Id = {0}",
            "Type" => "SELECT Type AS Value FROM Metrics WHERE Id = {0}",
            _ => throw new ArgumentOutOfRangeException(nameof(column), column, null)
        };

        await using var context = Context();
        var values = new int?[ids.Length];
        for (var i = 0; i < ids.Length; i++)
        {
            values[i] = (await context.Database.SqlQueryRaw<int?>(sql, ids[i]).ToListAsync()).Single();
        }

        return values;
    }

    private async Task<bool> IsKindValueNullableAsync()
    {
        await using var context = Context();
        var rows = await context.Database
            .SqlQueryRaw<int>("SELECT CAST(is_nullable AS int) AS Value FROM sys.columns WHERE object_id = OBJECT_ID(N'Metrics') AND name = N'KindValue'")
            .ToListAsync();
        return rows.Single() == 1;
    }

    // The Metric mapping of the #5094 backend: Kind is read from the computed column, and new metrics get KindValue.
    private sealed class PreviousMetric
    {
        public long Id { get; set; }

        public DateTimeOffset CreatedAt { get; set; }

        public long StatisticId { get; set; }

        public int Value { get; set; }

        public string Name { get; set; } = null!;

        public MetricKind Kind { get; set; }

        public MetricPrefix? Prefix { get; set; }

        public bool IsAutoSynced { get; set; }

        public bool IsHidden { get; set; }

        public long Priority { get; set; }

        public byte[] RowVersion { get; set; } = [];
    }

    private sealed class PreviousMetricsContext(DbContextOptions<PreviousMetricsContext> options) : DbContext(options)
    {
        public const string KindValue = "KindValue";

        public DbSet<PreviousMetric> Metrics => Set<PreviousMetric>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            var metric = modelBuilder.Entity<PreviousMetric>();
            metric.ToTable("Metrics");
            metric.Property(m => m.Kind).HasComputedColumnSql(
                "COALESCE([KindValue], CASE WHEN [Type] = 2 THEN 1 ELSE 0 END)",
                stored: false);
            metric.Property<int?>(KindValue);
            metric.Property<int>("Type").HasDefaultValue(0);
            metric.Property(m => m.IsAutoSynced).HasDefaultValue(false);
            metric.Property(m => m.IsHidden).HasDefaultValue(false);
            metric.Property(m => m.RowVersion).IsRowVersion();
        }
    }
}

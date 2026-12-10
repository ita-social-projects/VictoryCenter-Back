using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using VictoryCenter.DAL.Data;
using VictoryCenter.DAL.Entities;
using VictoryCenter.DAL.Enums;
using VictoryCenter.IntegrationTests.StorageLifecycle;

namespace VictoryCenter.IntegrationTests.Migrations;

public class AddMetricKindValueMigrationTests : IAsyncLifetime
{
    private const string DatabasePrefix = "VictoryCenter_MetricKindValueMigrationTests_";
    private const string PreviousMigration = "_AddMetricKind";
    private const string TargetMigration = "_AddMetricKindValue";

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
    public async Task Up_KeepsKindsComputedFromType()
    {
        var ids = await SeedStatisticAsync(TherapyHours, Raised, Partners, Programs);

        await MigrateAsync(_target);

        Assert.Equal(new[] { 0, 1, 0, 0 }, await GetValuesAsync("Kind", ids));
        Assert.Equal(new[] { TherapyHours, Raised, Partners, Programs }, await GetValuesAsync("Type", ids));
        Assert.Equal(0, await CountMetricsWithKindValueAsync());
    }

    [StorageSqlServerFact]
    public async Task UpAndDown_PreserveMetricDataAndLocalizations()
    {
        var ids = await SeedStatisticAsync(TherapyHours, Raised, Partners, Programs);
        await SetNonDefaultMetricDataAsync(ids);
        var before = await SnapshotAsync();
        Assert.Equal(8, before.Length); // 4 metrics and 4 localizations, so the comparison cannot pass vacuously.

        await MigrateAsync(_target);
        var afterUp = await SnapshotAsync();

        await MigrateAsync(_previous);
        var afterDown = await SnapshotAsync();

        Assert.Equal(before, afterUp);
        Assert.Equal(before, afterDown);
        Assert.False(await KindValueColumnExistsAsync());
    }

    [StorageSqlServerFact]
    public async Task CurrentModel_SavesKindOfNewMetricsWithoutType()
    {
        var statisticId = await GetStatisticIdAsync((await SeedStatisticAsync(Partners))[0]);
        await MigrateAsync(_target);

        long[] ids =
        [
            await InsertWithCurrentModelAsync(statisticId, MetricKind.RaisedFunds),
            await InsertWithCurrentModelAsync(statisticId, MetricKind.Standard),
        ];

        Assert.Equal(new[] { 1, 0 }, await GetValuesAsync("Kind", ids));
        Assert.Equal(new[] { 0, 0 }, await GetValuesAsync("Type", ids));
    }

    [StorageSqlServerFact]
    public async Task Down_SetsTypeSoThatComputedKindKeepsSavedKinds()
    {
        var ids = await SeedStatisticAsync(Partners, Raised);
        var statisticId = await GetStatisticIdAsync(ids[0]);
        await MigrateAsync(_target);
        long[] all =
        [
            .. ids,
            await InsertWithCurrentModelAsync(statisticId, MetricKind.RaisedFunds),
            await InsertWithCurrentModelAsync(statisticId, MetricKind.Standard),
        ];

        await MigrateAsync(_previous);

        Assert.Equal(new[] { 0, 1, 1, 0 }, await GetValuesAsync("Kind", all));
        Assert.Equal(new[] { Partners, Raised, Raised, Partners }, await GetValuesAsync("Type", all));
    }

    [StorageSqlServerFact]
    public async Task PreviousBackendModel_KeepsMetricCompositionAfterUp()
    {
        // A block missing its Raised Funds metric, partly created by the current backend.
        var ids = await SeedStatisticAsync(Partners, Programs);
        var statisticId = await GetStatisticIdAsync(ids[0]);
        await MigrateAsync(_target);
        await InsertWithCurrentModelAsync(statisticId, MetricKind.Standard);

        // The #4940 backend reads the kinds, updates a metric and inserts the missing Raised Funds metric,
        // setting only Type, as its startup seeding does.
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
            previous.Entry(inserted).Property("Type").CurrentValue = Raised;
            await previous.SaveChangesAsync();
            Assert.Equal(MetricKind.RaisedFunds, inserted.Kind);
        }

        // Read the computed Kind column, as the #5094 backend does; the current model reads KindValue instead.
        await using var reader = PreviousContext();
        var stored = await reader.Metrics.AsNoTracking()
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

    private async Task<long> InsertWithCurrentModelAsync(long statisticId, MetricKind kind)
    {
        await using var context = Context();
        var metric = new Metric
        {
            StatisticId = statisticId,
            Name = "Inserted by current backend",
            Kind = kind,
            Priority = 10,
            CreatedAt = DateTimeOffset.UtcNow,
        };
        context.Metrics.Add(metric);
        await context.SaveChangesAsync();
        return metric.Id;
    }

    private async Task<long[]> SeedStatisticAsync(params int[] typesInPriorityOrder)
    {
        await using var context = Context();
        var mainPageId = await InsertAsync(
            context,
            "INSERT INTO MainPages (Title, Description, CreatedAt) OUTPUT INSERTED.Id AS Value VALUES (N'Main', N'Description', SYSDATETIMEOFFSET())");
        var statisticId = await InsertAsync(
            context,
            "INSERT INTO ImpactStatistics (MainPageId, Title, CreatedAt) OUTPUT INSERTED.Id AS Value VALUES ({0}, N'Impact', SYSDATETIMEOFFSET())",
            mainPageId);

        var ids = new long[typesInPriorityOrder.Length];
        for (var i = 0; i < typesInPriorityOrder.Length; i++)
        {
            ids[i] = await InsertAsync(
                context,
                "INSERT INTO Metrics (StatisticId, Name, Value, Type, Priority, CreatedAt) OUTPUT INSERTED.Id AS Value VALUES ({0}, {1}, {2}, {3}, {4}, SYSDATETIMEOFFSET())",
                statisticId,
                $"Metric {i}",
                i,
                typesInPriorityOrder[i],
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

    private async Task<int[]> GetValuesAsync(string column, long[] ids)
    {
        var sql = column switch
        {
            "Kind" => "SELECT Kind AS Value FROM Metrics WHERE Id = {0}",
            "Type" => "SELECT Type AS Value FROM Metrics WHERE Id = {0}",
            _ => throw new ArgumentOutOfRangeException(nameof(column), column, null)
        };

        await using var context = Context();
        var values = new int[ids.Length];
        for (var i = 0; i < ids.Length; i++)
        {
            values[i] = (await context.Database.SqlQueryRaw<int>(sql, ids[i]).ToListAsync()).Single();
        }

        return values;
    }

    private async Task<int> CountMetricsWithKindValueAsync()
    {
        await using var context = Context();
        return (await context.Database
            .SqlQueryRaw<int>("SELECT COUNT(*) AS Value FROM Metrics WHERE KindValue IS NOT NULL")
            .ToListAsync()).Single();
    }

    private async Task<bool> KindValueColumnExistsAsync()
    {
        await using var context = Context();
        var rows = await context.Database
            .SqlQueryRaw<int>("SELECT CASE WHEN COL_LENGTH(N'Metrics', N'KindValue') IS NULL THEN 0 ELSE 1 END AS Value")
            .ToListAsync();
        return rows.Single() == 1;
    }

    // The Metric mapping of the #4940 backend: Kind is read from the database, and Type is written instead.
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
        public DbSet<PreviousMetric> Metrics => Set<PreviousMetric>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            var metric = modelBuilder.Entity<PreviousMetric>();
            metric.ToTable("Metrics");
            metric.Property(m => m.Kind).HasComputedColumnSql("CASE WHEN [Type] = 2 THEN 1 ELSE 0 END", stored: false);
            metric.Property<int>("Type").IsRequired();
            metric.Property(m => m.IsAutoSynced).HasDefaultValue(false);
            metric.Property(m => m.IsHidden).HasDefaultValue(false);
            metric.Property(m => m.RowVersion).IsRowVersion();
        }
    }
}

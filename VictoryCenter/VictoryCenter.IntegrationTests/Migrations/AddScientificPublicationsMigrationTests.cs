using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using VictoryCenter.DAL.Data;
using VictoryCenter.IntegrationTests.StorageLifecycle;

namespace VictoryCenter.IntegrationTests.Migrations;

public class AddScientificPublicationsMigrationTests : IAsyncLifetime
{
    private const string DatabasePrefix = "VictoryCenter_ScientificPublicationsMigrationTests_";
    private const string PreviousMigration = "_AddMetricKindValue";
    private const string TargetMigration = "_AddScientificPublications";

    private readonly string _databaseName = DatabasePrefix + Guid.NewGuid().ToString("N");
    private DbContextOptions<VictoryCenterDbContext> _databaseOptions = null!;
    private string _previous = null!;
    private string _target = null!;

    public async Task InitializeAsync()
    {
        var connection = Environment.GetEnvironmentVariable(StorageSqlServerFactAttribute.ConnectionVariable);
        if (string.IsNullOrWhiteSpace(connection))
        {
            return;
        }

        var connectionString = new SqlConnectionStringBuilder(connection)
        {
            InitialCatalog = _databaseName,
            ConnectTimeout = 10
        }.ConnectionString;
        _databaseOptions = new DbContextOptionsBuilder<VictoryCenterDbContext>()
            .UseSqlServer(connectionString, sql => sql.MigrationsHistoryTable("__EFMigrationsHistory", "entity_framework"))
            .Options;

        await using var context = Context();
        var migrations = context.Database.GetMigrations().ToArray();
        _previous = migrations.Single(migration => migration.EndsWith(PreviousMigration, StringComparison.Ordinal));
        _target = migrations.Single(migration => migration.EndsWith(TargetMigration, StringComparison.Ordinal));
        await context.GetService<IMigrator>().MigrateAsync(_previous);
    }

    [StorageSqlServerFact]
    public async Task UpAndDown_PreserveExistingData()
    {
        await SeedExistingDataAsync();
        var before = await SnapshotAsync();
        Assert.Contains(before, row => row.Contains("report.pdf", StringComparison.Ordinal)); // So the comparison cannot pass vacuously.

        await MigrateAsync(_target);
        Assert.Equal(before, await SnapshotAsync());
        Assert.True(await TableExistsAsync("ScientificPublications"));
        Assert.True(await TableExistsAsync("ScientificPublicationLocalizations"));

        await MigrateAsync(_previous);
        Assert.Equal(before, await SnapshotAsync());
        Assert.False(await TableExistsAsync("ScientificPublications"));
        Assert.False(await TableExistsAsync("ScientificPublicationLocalizations"));
    }

    [StorageSqlServerFact]
    public async Task Up_AcceptsPdfOnlyUrlOnlyAndBoth()
    {
        await MigrateAsync(_target);

        await InsertPublicationAsync(1, pdfBlobName: "a.pdf", externalUrl: null);
        await InsertPublicationAsync(2, pdfBlobName: null, externalUrl: "https://example.com");
        await InsertPublicationAsync(3, pdfBlobName: "b.pdf", externalUrl: "https://example.com");

        Assert.Equal(3, await CountAsync("ScientificPublications"));
    }

    [StorageSqlServerFact]
    public async Task Up_RejectsPublicationWithoutAnyResource()
    {
        await MigrateAsync(_target);

        var exception = await Assert.ThrowsAnyAsync<Exception>(
            () => InsertPublicationAsync(1, pdfBlobName: null, externalUrl: null));

        Assert.Contains("CK_ScientificPublications_ResourceRequired", exception.ToString(), StringComparison.Ordinal);
        Assert.Equal(0, await CountAsync("ScientificPublications"));
    }

    [StorageSqlServerFact]
    public async Task Up_RejectsDuplicatePriority()
    {
        await MigrateAsync(_target);
        await InsertPublicationAsync(1, pdfBlobName: "a.pdf", externalUrl: null);

        await Assert.ThrowsAnyAsync<Exception>(() => InsertPublicationAsync(1, pdfBlobName: "b.pdf", externalUrl: null));

        Assert.Equal(1, await CountAsync("ScientificPublications"));
    }

    [StorageSqlServerFact]
    public async Task Up_DeletingPublicationCascadesToLocalizations()
    {
        await MigrateAsync(_target);
        var languageId = await InsertLanguageAsync();
        var publicationId = await InsertPublicationAsync(1, pdfBlobName: null, externalUrl: "https://example.com");
        await using (var context = Context())
        {
            await context.Database.ExecuteSqlRawAsync(
                "INSERT INTO ScientificPublicationLocalizations (EntityId, LanguageId, Title, Description, TranslationStatus, CreatedAt) "
                + "VALUES ({0}, {1}, N'Title', N'Description', 1, SYSDATETIMEOFFSET())",
                publicationId,
                languageId);
            await context.Database.ExecuteSqlRawAsync("DELETE FROM ScientificPublications WHERE Id = {0}", publicationId);
        }

        Assert.Equal(0, await CountAsync("ScientificPublicationLocalizations"));
    }

    public async Task DisposeAsync()
    {
        if (_databaseOptions is null)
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

    private static async Task<long> InsertAsync(VictoryCenterDbContext context, string sql, params object[] parameters)
    {
        var rows = await context.Database.SqlQueryRaw<long>(sql, parameters).ToListAsync();
        return rows.Single();
    }

    private VictoryCenterDbContext Context() => new(_databaseOptions);

    private async Task MigrateAsync(string migration)
    {
        await using var context = Context();
        await context.GetService<IMigrator>().MigrateAsync(migration);
    }

    private async Task<long> InsertLanguageAsync()
    {
        await using var context = Context();
        return await InsertAsync(
            context,
            "INSERT INTO LocalizationLanguages (Code, Name, CreatedAt) OUTPUT INSERTED.Id AS Value VALUES (N'zz', N'Test language', SYSDATETIMEOFFSET())");
    }

    private async Task SeedExistingDataAsync()
    {
        var languageId = await InsertLanguageAsync();
        await using var context = Context();
        await context.Database.ExecuteSqlRawAsync(
            "INSERT INTO media.PdfReports (Name, BlobName, FileSizeBytes, Priority, LanguageId, CreatedAt) "
            + "VALUES (N'Report', N'report.pdf', 10, 1, {0}, SYSDATETIMEOFFSET())",
            languageId);
    }

    private async Task<string[]> SnapshotAsync()
    {
        await using var context = Context();
        var languages = await context.Database.SqlQueryRaw<string>(
            "SELECT CONCAT_WS('|', Id, Code, Name) AS Value FROM LocalizationLanguages").ToListAsync();
        var reports = await context.Database.SqlQueryRaw<string>(
            "SELECT CONCAT_WS('|', Id, Name, BlobName, FileSizeBytes, Priority, LanguageId) AS Value FROM media.PdfReports").ToListAsync();
        return [.. languages.Order(StringComparer.Ordinal), .. reports.Order(StringComparer.Ordinal)];
    }

    private async Task<long> InsertPublicationAsync(long priority, string? pdfBlobName, string? externalUrl)
    {
        await using var context = Context();
        return await InsertAsync(
            context,
            "INSERT INTO ScientificPublications (Title, Description, PdfBlobName, ExternalUrl, Priority, Status, UpdatedAt, CreatedAt) "
            + "OUTPUT INSERTED.Id AS Value VALUES (N'Title', N'Description', {0}, {1}, {2}, 0, SYSDATETIMEOFFSET(), SYSDATETIMEOFFSET())",
            (object?)pdfBlobName ?? DBNull.Value,
            (object?)externalUrl ?? DBNull.Value,
            priority);
    }

    private async Task<int> CountAsync(string table)
    {
        await using var context = Context();
        var sql = table switch
        {
            "ScientificPublications" => "SELECT COUNT(*) AS Value FROM ScientificPublications",
            "ScientificPublicationLocalizations" => "SELECT COUNT(*) AS Value FROM ScientificPublicationLocalizations",
            _ => throw new ArgumentOutOfRangeException(nameof(table), table, null)
        };

        return (await context.Database.SqlQueryRaw<int>(sql).ToListAsync()).Single();
    }

    private async Task<bool> TableExistsAsync(string table)
    {
        await using var context = Context();
        var rows = await context.Database
            .SqlQueryRaw<int>("SELECT CASE WHEN OBJECT_ID({0}, N'U') IS NULL THEN 0 ELSE 1 END AS Value", table)
            .ToListAsync();
        return rows.Single() == 1;
    }
}

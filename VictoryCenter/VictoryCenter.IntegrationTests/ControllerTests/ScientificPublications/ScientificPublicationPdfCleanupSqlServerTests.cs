using System.Globalization;
using System.Net.Http.Headers;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using VictoryCenter.BLL.Services.PdfStorage;
using VictoryCenter.BLL.Services.StorageLifecycle;
using VictoryCenter.DAL.Data;
using VictoryCenter.DAL.Entities;
using VictoryCenter.DAL.Enums;
using VictoryCenter.IntegrationTests.Utils;
using VictoryCenter.IntegrationTests.Utils.DbFixture;

namespace VictoryCenter.IntegrationTests.ControllerTests.ScientificPublications;

/// <summary>
/// Runs the real handlers, the real PDF storage and a real SQL Server: when the database save fails after the PDF was
/// uploaded, the uploaded file must not stay behind.
/// </summary>
public sealed class ScientificPublicationPdfCleanupSqlServerTests : IAsyncLifetime
{
    private const string BaseUrl = "/api/ScientificPublications";
    private static readonly byte[] PdfBytes = [0x25, 0x50, 0x44, 0x46, 0x2D, 0x31, 0x2E, 0x34, 0x0A];

    private readonly FailingSaveInterceptor _failingSave = new();
    private VictoryCenterWebApplicationFactory<Program>? _factory;
    private HttpClient _client = null!;
    private string? _databaseConnectionString;

    public async Task InitializeAsync()
    {
        var connection = Environment.GetEnvironmentVariable(MainPageSqlServerFixture.ConnectionVariable);
        if (string.IsNullOrWhiteSpace(connection))
        {
            if (MainPageSqlServerFixture.IsRunningInCi())
            {
                throw new InvalidOperationException(
                    $"{MainPageSqlServerFixture.ConnectionVariable} is not set. SQL Server tests are mandatory in CI.");
            }

            return;
        }

        var builder = new SqlConnectionStringBuilder(connection);
        if (!builder.DataSource.StartsWith("127.0.0.1,", StringComparison.OrdinalIgnoreCase) &&
            !builder.DataSource.StartsWith("localhost,", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("SQL integration tests require a disposable local SQL Server.");
        }

        builder.InitialCatalog = $"VictoryCenter_PdfCleanupTests_{Guid.NewGuid():N}";
        _databaseConnectionString = builder.ConnectionString;
        _factory = new VictoryCenterWebApplicationFactory<Program>(
            sqlServerConnectionString: _databaseConnectionString,
            sqlServerSaveInterceptor: _failingSave);
        _client = _factory.CreateDefaultClient();
        _client.DefaultRequestHeaders.Authorization =
            await IntegrationTestDbFixture.CreateAdminAuthorizationHeaderAsync(_factory.Services);
    }

    public async Task DisposeAsync()
    {
        if (_factory is null)
        {
            return;
        }

        _client.Dispose();
        await _factory.DisposeAsync();
        _factory = null;

        var options = new DbContextOptionsBuilder<VictoryCenterDbContext>()
            .UseSqlServer(_databaseConnectionString!)
            .Options;
        await using var db = new VictoryCenterDbContext(options);
        await db.Database.EnsureDeletedAsync();
    }

    [SqlServerFact]
    public async Task Create_SaveFailsAfterPdfUpload_ShouldRemoveUploadedPdf()
    {
        _failingSave.FailOnPublicationSave = true;
        using var form = Form("Title", "Description", PdfBytes);

        using var response = await _client.PostAsync(BaseUrl, form);

        Assert.False(response.IsSuccessStatusCode);
        Assert.Single(PdfFiles());
        await ProcessPendingStorageOperationsAsync();
        Assert.Empty(PdfFiles());
        await using var scope = _factory!.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<VictoryCenterDbContext>();
        Assert.False(await db.ScientificPublications.AnyAsync());
    }

    [SqlServerFact]
    public async Task Create_SaveSucceeds_ShouldKeepUploadedPdfAfterCleanup()
    {
        using var form = Form("Title", "Description", PdfBytes);

        using var response = await _client.PostAsync(BaseUrl, form);

        Assert.True(response.IsSuccessStatusCode);
        await ProcessPendingStorageOperationsAsync();
        Assert.Single(PdfFiles());
    }

    [SqlServerFact]
    public async Task Update_SaveFailsAfterPdfUpload_ShouldRemoveReplacementAndKeepOldPdf()
    {
        using var createForm = Form("Title", "Description", PdfBytes);
        using var created = await _client.PostAsync(BaseUrl, createForm);
        Assert.True(created.IsSuccessStatusCode);
        var oldBlob = Assert.Single(PdfFiles());
        long id;
        await using (var scope = _factory!.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<VictoryCenterDbContext>();
            id = await db.ScientificPublications.Select(p => p.Id).SingleAsync();
        }

        _failingSave.FailOnPublicationSave = true;
        using var updateForm = Form("Changed", "Description", [.. PdfBytes, 0x0A]);
        using var response = await _client.PutAsync($"{BaseUrl}/{id}", updateForm);

        Assert.False(response.IsSuccessStatusCode);
        Assert.Equal(2, PdfFiles().Length);
        await ProcessPendingStorageOperationsAsync();
        Assert.Equal(oldBlob, Assert.Single(PdfFiles()));
        await using var verifyScope = _factory.Services.CreateAsyncScope();
        var verifyDb = verifyScope.ServiceProvider.GetRequiredService<VictoryCenterDbContext>();
        var stored = await verifyDb.ScientificPublications.AsNoTracking().SingleAsync();
        Assert.Equal("Title", stored.Title);
        Assert.Equal(Path.GetFileName(oldBlob), stored.PdfBlobName);
    }

    private static MultipartFormDataContent Form(string title, string description, byte[] file)
    {
        var form = new MultipartFormDataContent
        {
            { new StringContent(title), "Title" },
            { new StringContent(description), "Description" },
            { new StringContent(((int)Status.Draft).ToString(CultureInfo.InvariantCulture)), "Status" },
            { new StringContent("false"), "RemovePdf" }
        };
        var content = new ByteArrayContent(file);
        content.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
        form.Add(content, "File", "paper.pdf");
        return form;
    }

    private string[] PdfFiles()
    {
        var path = _factory!.Services.GetRequiredService<IOptions<PdfEnvironmentVariables>>().Value.FullPath;
        return Directory.Exists(path) ? Directory.GetFiles(path, "*.pdf") : [];
    }

    private async Task ProcessPendingStorageOperationsAsync()
    {
        await using var scope = _factory!.Services.CreateAsyncScope();
        var processor = scope.ServiceProvider.GetRequiredService<StorageOperationProcessor>();
        while (await processor.ProcessBatchAsync(CancellationToken.None) > 0)
        {
        }
    }

    private sealed class FailingSaveInterceptor : SaveChangesInterceptor
    {
        public bool FailOnPublicationSave { get; set; }

        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData,
            InterceptionResult<int> result,
            CancellationToken cancellationToken = default)
        {
            if (FailOnPublicationSave && eventData.Context!.ChangeTracker.Entries<ScientificPublication>()
                    .Any(entry => entry.State is EntityState.Added or EntityState.Modified))
            {
                throw new DbUpdateException("Simulated database failure after the PDF upload.");
            }

            return base.SavingChangesAsync(eventData, result, cancellationToken);
        }
    }
}

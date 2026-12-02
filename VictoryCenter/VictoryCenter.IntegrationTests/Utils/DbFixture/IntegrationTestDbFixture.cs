using System.Net.Http.Headers;
using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using VictoryCenter.BLL.Constants;
using VictoryCenter.BLL.Interfaces.TokenService;
using VictoryCenter.BLL.Services.BlobStorage;
using VictoryCenter.BLL.Services.PdfStorage;
using VictoryCenter.BLL.Services.StorageLifecycle;
using VictoryCenter.DAL.Data;
using VictoryCenter.DAL.Entities;
using VictoryCenter.IntegrationTests.Utils.Seeders;
using VictoryCenter.WebAPI.Extensions;

namespace VictoryCenter.IntegrationTests.Utils.DbFixture;

public class IntegrationTestDbFixture : IAsyncLifetime
{
    private const string TestAdminEmail = "testadmin@victorycenter.com";
    private const string TestAdminPassword = "TestPassword123!";

    private IServiceScope? _scope;

    public IntegrationTestDbFixture()
    {
    }

    public VictoryCenterWebApplicationFactory<Program> Factory { get; private set; } = null!;
    public BlobEnvironmentVariables BlobEnvironmentVariables { get; private set; } = null!;
    public PdfEnvironmentVariables PdfEnvironmentVariables { get; private set; } = null!;
    public HttpClient HttpClient { get; private set; } = null!;
    public VictoryCenterDbContext DbContext { get; private set; } = null!;
    public SeederManager SeederManager { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        await CreateFreshWebApplicationAsync();
    }

    public async Task ProcessPendingStorageOperationsAsync()
    {
        await using var scope = Factory.Services.CreateAsyncScope();
        var processor = scope.ServiceProvider.GetRequiredService<StorageOperationProcessor>();
        while (await processor.ProcessBatchAsync(CancellationToken.None) > 0)
        {
        }
    }

    public async Task DisposeAsync()
    {
        await DisposeCurrentApplicationAsync();

        if (BlobEnvironmentVariables is not null && Directory.Exists(BlobEnvironmentVariables.FullPath))
        {
            Directory.Delete(BlobEnvironmentVariables.FullPath, recursive: true);
        }

        if (PdfEnvironmentVariables is not null && Directory.Exists(PdfEnvironmentVariables.FullPath))
        {
            Directory.Delete(PdfEnvironmentVariables.FullPath, recursive: true);
        }
    }

    public static async Task<AuthenticationHeaderValue> CreateAdminAuthorizationHeaderAsync(IServiceProvider serviceProvider)
    {
        await using var scope = serviceProvider.CreateAsyncScope();
        var admin = await EnsureTestAdminUserAsync(scope.ServiceProvider);
        var tokenService = scope.ServiceProvider.GetRequiredService<ITokenService>();
        var accessToken = tokenService.CreateAccessToken([
            new Claim(ClaimTypes.Email, admin.Email!),
            new Claim(ClaimTypes.NameIdentifier, admin.Id.ToString()),
            new Claim(AuthConstants.SecurityStampHashClaimType, tokenService.HashSecurityStamp(admin.SecurityStamp!))
        ]);

        return new AuthenticationHeaderValue("Bearer", accessToken);
    }

    public async Task CreateFreshWebApplicationAsync()
    {
        await DisposeCurrentApplicationAsync();
        InitializeServices();
        Directory.CreateDirectory(PdfEnvironmentVariables.FullPath);
        await InitializeDatabaseAsync();
        InitializeSeeders();
        if (!await SeederManager.SeedAllAsync())
        {
            throw new InvalidOperationException(
                "Integration test database seeding failed; refusing to run tests against incomplete data.");
        }
    }

    public async Task ResetDatabaseAsync()
    {
        DbContext.ChangeTracker.Clear();
        RecreateDirectory(BlobEnvironmentVariables.FullPath);
        RecreateDirectory(PdfEnvironmentVariables.FullPath);
        await DbContext.Database.EnsureDeletedAsync();
        await DbContext.Database.EnsureCreatedAsync();
        await Factory.Services.CreateInitialDataAsync();

        HttpClient.Dispose();
        HttpClient = Factory.CreateDefaultClient(new ContentLockTestHandler(Factory.Services));
        var scope = _scope ?? throw new InvalidOperationException("Integration test service scope is not initialized.");
        HttpClient.DefaultRequestHeaders.Authorization = await CreateAdminAuthorizationHeaderAsync(scope.ServiceProvider);

        InitializeSeeders();
        if (!await SeederManager.SeedAllAsync())
        {
            throw new InvalidOperationException(
                "Integration test database seeding failed; refusing to run tests against incomplete data.");
        }
    }

    public async Task ResetDatabaseAsync()
    {
        DbContext.ChangeTracker.Clear();
        RecreateDirectory(BlobEnvironmentVariables.FullPath);
        RecreateDirectory(PdfEnvironmentVariables.FullPath);
        await DbContext.Database.EnsureDeletedAsync();
        await DbContext.Database.EnsureCreatedAsync();
        await Factory.Services.CreateInitialDataAsync();
        HttpClient.Dispose();
        HttpClient = Factory.CreateClient();
        HttpClient.DefaultRequestHeaders.Authorization = await CreateAdminAuthorizationHeaderAsync(_scope.ServiceProvider);
        InitializeSeeders();
        await SeederManager.SeedAllAsync();
    }

    private void InitializeServices()
    {
        Factory = new VictoryCenterWebApplicationFactory<Program>();
        _scope = Factory.Services.CreateScope();
        HttpClient = Factory.CreateDefaultClient(new ContentLockTestHandler(Factory.Services));

        var options = _scope.ServiceProvider.GetRequiredService<IOptions<BlobEnvironmentVariables>>();
        var pdfOptions = _scope.ServiceProvider.GetRequiredService<IOptions<PdfEnvironmentVariables>>();
        PdfEnvironmentVariables = pdfOptions.Value;
        BlobEnvironmentVariables = options.Value;

        DbContext = _scope.ServiceProvider.GetRequiredService<VictoryCenterDbContext>();
    }

    private async Task DisposeCurrentApplicationAsync()
    {
        HttpClient?.Dispose();
        _scope?.Dispose();
        _scope = null;
        if (Factory is not null)
        {
            await Factory.DisposeAsync();
            Factory = null!;
        }

        SeederManager = null!;
    }

    private async Task InitializeDatabaseAsync()
    {
        var scope = _scope ?? throw new InvalidOperationException("Integration test service scope is not initialized.");
        await DbContext.Database.EnsureCreatedAsync();
        HttpClient.DefaultRequestHeaders.Authorization = await CreateAdminAuthorizationHeaderAsync(scope.ServiceProvider);
    }

    private void InitializeSeeders()
    {
        var scope = _scope ?? throw new InvalidOperationException("Integration test service scope is not initialized.");
        SeederManager = new SeederManager(scope.ServiceProvider);
    }

    private static async Task<AdminUser> EnsureTestAdminUserAsync(IServiceProvider serviceProvider)
    {
        var userManager = serviceProvider.GetRequiredService<UserManager<AdminUser>>();
        var existing = await userManager.FindByEmailAsync(TestAdminEmail);
        if (existing != null)
        {
            return existing;
        }

        var admin = new AdminUser
        {
            UserName = TestAdminEmail,
            Email = TestAdminEmail,
            EmailConfirmed = true,
            CreatedAt = DateTimeOffset.UtcNow,
            RefreshToken = "refresh_token",
            RefreshTokenValidTo = DateTimeOffset.MaxValue
        };
        var result = await userManager.CreateAsync(admin, TestAdminPassword);
        if (!result.Succeeded)
        {
            throw new InvalidOperationException(
                $"Failed to create test admin user: {string.Join(", ", result.Errors.Select(e => e.Description))}");
        }

        return admin;
    }

    private static void RecreateDirectory(string path)
    {
        if (Directory.Exists(path))
        {
            Directory.Delete(path, recursive: true);
        }

        Directory.CreateDirectory(path);
    }
}

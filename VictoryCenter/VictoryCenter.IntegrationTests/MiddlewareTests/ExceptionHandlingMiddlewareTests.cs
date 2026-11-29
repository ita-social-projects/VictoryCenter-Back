using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using VictoryCenter.IntegrationTests.Utils;
using VictoryCenter.IntegrationTests.Utils.DbFixture;
using VictoryCenter.WebAPI.ErrorHandling;

namespace VictoryCenter.IntegrationTests.MiddlewareTests;

[Collection("SharedIntegrationTests")]
public class ExceptionHandlingMiddlewareTests : IAsyncLifetime
{
    private readonly WebApplicationFactory<Program> _customFactory;
    private readonly HttpClient _client;
    private readonly InMemoryLoggerProvider _loggerProvider;

    public ExceptionHandlingMiddlewareTests(IntegrationTestDbFixture fixture)
    {
        _loggerProvider = new InMemoryLoggerProvider();

        _customFactory = fixture.Factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureLogging(logging =>
            {
                logging.ClearProviders();
                logging.AddProvider(_loggerProvider);
            });

            builder.ConfigureServices(services =>
            {
                services
                    .AddControllers()
                    .AddApplicationPart(typeof(FakeErrorController).Assembly)
                    .AddControllersAsServices();
            });
        });

        _client = _customFactory.CreateClient();
    }

    public Task InitializeAsync() => Task.CompletedTask;

    public async Task DisposeAsync()
    {
        _client.Dispose();
        await _customFactory.DisposeAsync();
    }

    [Fact]
    public async Task InvokeAsync_ShouldReturn500AndLogCritical_WhenUnhandledExceptionThrown()
    {
        var response = await _client.GetAsync("/api/Test/ThrowException");
        var content = await response.Content.ReadAsStringAsync();

        Assert.Equal(500, (int)response.StatusCode);

        var pd = JsonSerializer.Deserialize<ProblemDetails>(content);

        Assert.NotNull(pd);
        Assert.Equal(500, pd.Status);
        Assert.Equal("Internal Server Error", pd.Title);
        Assert.Contains("error occurred", pd.Detail);

        var categoryName = typeof(ApiExceptionHandler).FullName;
        var log = _loggerProvider.Entries.Last(e => e.Category == categoryName);

        Assert.Equal(LogLevel.Critical, log.LogLevel);
        Assert.Contains("Unhandled exception occured while processing request", log.Message);
    }

    [Fact]
    public async Task InvokeAsync_ShouldReturn400WithFieldGroupedErrors_WhenValidationExceptionThrown()
    {
        var response = await _client.GetAsync("/api/Test/ThrowValidationException");
        var content = await response.Content.ReadAsStringAsync();

        Assert.Equal(400, (int)response.StatusCode);

        var pd = JsonSerializer.Deserialize<ValidationProblemDetails>(content);

        Assert.NotNull(pd);
        Assert.Equal(400, pd.Status);
        Assert.Equal("Bad Request", pd.Title);
        Assert.Contains("Name is required", pd.Errors["Name"]);

        var categoryName = typeof(ApiExceptionHandler).FullName;
        Assert.DoesNotContain(_loggerProvider.Entries, e => e.Category == categoryName);
    }
}

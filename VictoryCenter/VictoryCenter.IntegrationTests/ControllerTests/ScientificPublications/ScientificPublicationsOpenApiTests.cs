using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using VictoryCenter.IntegrationTests.Utils;
using VictoryCenter.IntegrationTests.Utils.DbFixture;

namespace VictoryCenter.IntegrationTests.ControllerTests.ScientificPublications;

public class ScientificPublicationsOpenApiTests : BaseTestClass
{
    public ScientificPublicationsOpenApiTests(IntegrationTestDbFixture fixture)
        : base(fixture)
    {
    }

    [Theory]
    [InlineData("/api/ScientificPublications", "get")]
    [InlineData("/api/ScientificPublications", "post")]
    [InlineData("/api/ScientificPublications/{id}", "get")]
    [InlineData("/api/ScientificPublications/{id}", "put")]
    [InlineData("/api/ScientificPublications/{id}", "delete")]
    [InlineData("/api/ScientificPublications/{id}/status", "put")]
    [InlineData("/api/ScientificPublications/reorder", "put")]
    [InlineData("/api/ScientificPublications/admin/{id}/file", "get")]
    [InlineData("/api/ScientificPublications/{id}/file", "get")]
    [InlineData("/api/ScientificPublications/published", "get")]
    [InlineData("/api/ScientificPublicationLocalizations", "post")]
    [InlineData("/api/ScientificPublicationLocalizations/{entityId}/{languageId}", "put")]
    [InlineData("/api/ScientificPublicationLocalizations/{entityId}/{languageId}", "delete")]
    [InlineData("/api/ScientificPublicationLocalizations/admin/entityId/{id}", "get")]
    [InlineData("/api/ScientificPublicationLocalizations/admin/languageId/{id}", "get")]
    [InlineData("/api/ScientificPublicationLocalizations/entityId/{id}", "get")]
    [InlineData("/api/ScientificPublicationLocalizations/languageId/{id}", "get")]
    public async Task Swagger_ShouldDocumentEndpoint(string path, string method)
    {
        using var document = await GetSwaggerAsync();

        var paths = document.RootElement.GetProperty("paths");
        Assert.True(paths.TryGetProperty(path, out var pathItem), $"{path} is not documented");
        Assert.True(pathItem.TryGetProperty(method, out _), $"{method.ToUpperInvariant()} {path} is not documented");
    }

    [Theory]
    [InlineData("post")]
    public async Task Swagger_CreateShouldAcceptMultipartFormWithFile(string method)
    {
        using var document = await GetSwaggerAsync();

        var content = document.RootElement.GetProperty("paths").GetProperty("/api/ScientificPublications")
            .GetProperty(method).GetProperty("requestBody").GetProperty("content");

        Assert.True(content.TryGetProperty("multipart/form-data", out var multipart));
        var properties = multipart.GetProperty("schema").GetProperty("properties");
        Assert.True(properties.TryGetProperty("File", out _));
        Assert.True(properties.TryGetProperty("ExternalUrl", out _));
        Assert.True(properties.TryGetProperty("Title", out _));
    }

    private async Task<JsonDocument> GetSwaggerAsync()
    {
        await using var factory = Fixture.Factory.WithWebHostBuilder(
            builder => builder.UseSetting(WebHostDefaults.EnvironmentKey, "Development"));
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/swagger/v1/swagger.json");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return JsonDocument.Parse(await response.Content.ReadAsStringAsync());
    }
}

using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using VictoryCenter.BLL.DTOs.Admin.ScientificPublications;
using VictoryCenter.BLL.DTOs.Public.ScientificPublications;
using VictoryCenter.DAL.Entities;
using VictoryCenter.DAL.Entities.Localization;
using VictoryCenter.DAL.Enums;
using VictoryCenter.IntegrationTests.Utils;
using VictoryCenter.IntegrationTests.Utils.DbFixture;

namespace VictoryCenter.IntegrationTests.ControllerTests.ScientificPublications;

public class ScientificPublicationsControllerTests : BaseTestClass
{
    private const string BaseUrl = "/api/ScientificPublications";
    private const string PublishedUrl = "/api/ScientificPublications/published";
    private static readonly byte[] PdfBytes = [0x25, 0x50, 0x44, 0x46, 0x2D, 0x31, 0x2E, 0x34, 0x0A];

    public ScientificPublicationsControllerTests(IntegrationTestDbFixture fixture)
        : base(fixture)
    {
    }

    [Fact]
    public async Task Create_PdfOnly_ShouldStoreFileAndMetadata()
    {
        using var form = Form("  Title  ", "  Description  ", Status.Draft, file: PdfBytes, fileName: "paper.pdf");

        var response = await Fixture.HttpClient.PostAsync(BaseUrl, form);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<ScientificPublicationDto>();
        Assert.NotNull(created);
        Assert.Equal("Title", created.Title);
        Assert.Equal("Description", created.Description);
        Assert.True(created.HasPdf);
        Assert.Equal("paper.pdf", created.PdfFileName);
        Assert.Equal(PdfBytes.Length, created.PdfFileSizeBytes);
        Assert.Equal($"{BaseUrl}/admin/{created.Id}/file", created.PdfUrl);
        Assert.Null(created.ExternalUrl);
        Assert.Equal(1, created.Priority);

        var stored = await Fixture.DbContext.ScientificPublications.AsNoTracking().SingleAsync();
        Assert.True(File.Exists(Path.Combine(Fixture.PdfEnvironmentVariables.FullPath, stored.PdfBlobName!)));
    }

    [Fact]
    public async Task Create_UrlOnly_ShouldPersistWithoutFile()
    {
        using var form = Form("Title", "Description", Status.Published, url: "  https://example.com/paper  ");

        var response = await Fixture.HttpClient.PostAsync(BaseUrl, form);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<ScientificPublicationDto>();
        Assert.NotNull(created);
        Assert.False(created.HasPdf);
        Assert.Null(created.PdfUrl);
        Assert.Equal("https://example.com/paper", created.ExternalUrl);
        Assert.Equal(Status.Published, created.Status);
        Assert.Empty(Directory.GetFiles(Fixture.PdfEnvironmentVariables.FullPath));
    }

    [Fact]
    public async Task Create_PdfAndUrl_ShouldKeepBothResources()
    {
        using var form = Form("Title", "Description", Status.Draft, url: "https://example.com/paper", file: PdfBytes);

        var response = await Fixture.HttpClient.PostAsync(BaseUrl, form);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<ScientificPublicationDto>();
        Assert.NotNull(created);
        Assert.True(created.HasPdf);
        Assert.Equal("https://example.com/paper", created.ExternalUrl);
    }

    [Fact]
    public async Task Create_AppendsAtEndOfOrder()
    {
        await AddPublicationAsync(Status.Published, priority: 1);
        using var form = Form("Second", "Description", Status.Draft, url: "https://example.com/second");

        var response = await Fixture.HttpClient.PostAsync(BaseUrl, form);

        var created = await response.Content.ReadFromJsonAsync<ScientificPublicationDto>();
        Assert.Equal(2, created!.Priority);
    }

    [Fact]
    public async Task Create_WithoutAnyResource_ShouldReturnBadRequest()
    {
        using var form = Form("Title", "Description", Status.Published);

        var response = await Fixture.HttpClient.PostAsync(BaseUrl, form);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.False(await Fixture.DbContext.ScientificPublications.AnyAsync());
    }

    [Theory]
    [InlineData("javascript:alert(1)")]
    [InlineData("data:text/html,<script>alert(1)</script>")]
    [InlineData("ftp://example.com/file")]
    [InlineData("//example.com/relative")]
    [InlineData("https://user:password@example.com/")]
    [InlineData("not a url")]
    public async Task Create_UnsafeUrl_ShouldReturnBadRequest(string url)
    {
        using var form = Form("Title", "Description", Status.Draft, url: url);

        var response = await Fixture.HttpClient.PostAsync(BaseUrl, form);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.False(await Fixture.DbContext.ScientificPublications.AnyAsync());
    }

    [Fact]
    public async Task Create_UnsafeUrlWithValidPdf_ShouldRejectAndNotStoreFile()
    {
        using var form = Form("Title", "Description", Status.Draft, url: "javascript:alert(1)", file: PdfBytes);

        var response = await Fixture.HttpClient.PostAsync(BaseUrl, form);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty(Directory.GetFiles(Fixture.PdfEnvironmentVariables.FullPath));
    }

    [Theory]
    [InlineData("", "Description")]
    [InlineData("   ", "Description")]
    [InlineData("Title", "")]
    [InlineData("Title", "   ")]
    public async Task Create_BlankTitleOrDescription_ShouldReturnBadRequest(string title, string description)
    {
        using var form = Form(title, description, Status.Draft, url: "https://example.com");

        var response = await Fixture.HttpClient.PostAsync(BaseUrl, form);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Create_TitleTooLong_ShouldReturnBadRequest()
    {
        using var form = Form(new string('t', 301), "Description", Status.Draft, url: "https://example.com");

        var response = await Fixture.HttpClient.PostAsync(BaseUrl, form);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Create_NonPdfContentType_ShouldReturnBadRequest()
    {
        using var form = Form("Title", "Description", Status.Draft, file: PdfBytes, contentType: "image/png");

        var response = await Fixture.HttpClient.PostAsync(BaseUrl, form);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.False(await Fixture.DbContext.ScientificPublications.AnyAsync());
    }

    [Fact]
    public async Task Create_FileWithoutPdfSignature_ShouldReturnBadRequestAndStoreNothing()
    {
        using var form = Form("Title", "Description", Status.Draft, file: "<html>not a pdf</html>"u8.ToArray());

        var response = await Fixture.HttpClient.PostAsync(BaseUrl, form);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.False(await Fixture.DbContext.ScientificPublications.AnyAsync());
        Assert.Empty(Directory.GetFiles(Fixture.PdfEnvironmentVariables.FullPath));
    }

    [Fact]
    public async Task Create_EmptyFile_ShouldReturnBadRequest()
    {
        using var form = Form("Title", "Description", Status.Draft, url: "https://example.com", file: Array.Empty<byte>());

        var response = await Fixture.HttpClient.PostAsync(BaseUrl, form);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Create_FileOverSizeLimit_ShouldReturnBadRequest()
    {
        using var form = Form("Title", "Description", Status.Draft, file: [.. PdfBytes, .. new byte[(10 * 1024 * 1024) + 1]]);

        var response = await Fixture.HttpClient.PostAsync(BaseUrl, form);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty(Directory.GetFiles(Fixture.PdfEnvironmentVariables.FullPath));
    }

    [Fact]
    public async Task GetById_ShouldReturnPublication_AndMissingShouldReturnNotFound()
    {
        var item = await AddPublicationAsync(Status.Draft, priority: 1);

        var found = await Fixture.HttpClient.GetAsync($"{BaseUrl}/{item.Id}");
        var missing = await Fixture.HttpClient.GetAsync($"{BaseUrl}/{long.MaxValue}");

        Assert.Equal(HttpStatusCode.OK, found.StatusCode);
        Assert.Equal(item.Title, (await found.Content.ReadFromJsonAsync<ScientificPublicationDto>())!.Title);
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
    }

    [Fact]
    public async Task GetAll_ShouldReturnAllStatusesInPriorityOrder()
    {
        var second = await AddPublicationAsync(Status.Draft, priority: 2);
        var first = await AddPublicationAsync(Status.Published, priority: 1);

        var items = await Fixture.HttpClient.GetFromJsonAsync<List<ScientificPublicationDto>>(BaseUrl);

        Assert.Equal([first.Id, second.Id], items!.Select(i => i.Id));
    }

    [Fact]
    public async Task Update_ReplacePdf_ShouldKeepNewFileAndCleanUpOldOne()
    {
        var item = await AddPublicationWithPdfAsync(Status.Draft, 1, "old");
        var oldPath = Path.Combine(Fixture.PdfEnvironmentVariables.FullPath, item.PdfBlobName!);
        using var form = Form("Updated", "Updated description", Status.Published, file: [.. PdfBytes, 0x31], fileName: "new.pdf");

        var response = await Fixture.HttpClient.PutAsync($"{BaseUrl}/{item.Id}", form);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        await Fixture.ProcessPendingStorageOperationsAsync();
        var stored = await Fixture.DbContext.ScientificPublications.AsNoTracking().SingleAsync(i => i.Id == item.Id);
        Assert.NotEqual(item.PdfBlobName, stored.PdfBlobName);
        Assert.Equal("new.pdf", stored.PdfFileName);
        Assert.Equal(PdfBytes.Length + 1, stored.PdfFileSizeBytes);
        Assert.Equal("Updated", stored.Title);
        Assert.Equal(Status.Published, stored.Status);
        Assert.True(File.Exists(Path.Combine(Fixture.PdfEnvironmentVariables.FullPath, stored.PdfBlobName!)));
        Assert.False(File.Exists(oldPath));
    }

    [Fact]
    public async Task Update_WithoutFile_ShouldKeepStoredPdf()
    {
        var item = await AddPublicationWithPdfAsync(Status.Draft, 1, "keep");
        using var form = Form("Updated", "Updated description", Status.Draft, url: "https://example.com/paper");

        var response = await Fixture.HttpClient.PutAsync($"{BaseUrl}/{item.Id}", form);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        await Fixture.ProcessPendingStorageOperationsAsync();
        var stored = await Fixture.DbContext.ScientificPublications.AsNoTracking().SingleAsync(i => i.Id == item.Id);
        Assert.Equal(item.PdfBlobName, stored.PdfBlobName);
        Assert.Equal("https://example.com/paper", stored.ExternalUrl);
        Assert.True(File.Exists(Path.Combine(Fixture.PdfEnvironmentVariables.FullPath, stored.PdfBlobName!)));
    }

    [Fact]
    public async Task Update_RemovePdfWithUrl_ShouldClearPdfAndDeleteFile()
    {
        var item = await AddPublicationWithPdfAsync(Status.Draft, 1, "remove", url: "https://example.com/paper");
        var path = Path.Combine(Fixture.PdfEnvironmentVariables.FullPath, item.PdfBlobName!);
        using var form = Form("Title", "Description", Status.Draft, url: "https://example.com/paper", removePdf: true);

        var response = await Fixture.HttpClient.PutAsync($"{BaseUrl}/{item.Id}", form);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        await Fixture.ProcessPendingStorageOperationsAsync();
        var stored = await Fixture.DbContext.ScientificPublications.AsNoTracking().SingleAsync(i => i.Id == item.Id);
        Assert.Null(stored.PdfBlobName);
        Assert.Null(stored.PdfFileName);
        Assert.Null(stored.PdfFileSizeBytes);
        Assert.False(File.Exists(path));
    }

    [Fact]
    public async Task Update_RemovePdfWithoutUrl_ShouldBeRejectedAndKeepFile()
    {
        var item = await AddPublicationWithPdfAsync(Status.Draft, 1, "stay");
        using var form = Form("Title", "Description", Status.Draft, removePdf: true);

        var response = await Fixture.HttpClient.PutAsync($"{BaseUrl}/{item.Id}", form);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        await Fixture.ProcessPendingStorageOperationsAsync();
        Assert.True(File.Exists(Path.Combine(Fixture.PdfEnvironmentVariables.FullPath, item.PdfBlobName!)));
        Assert.Equal(item.PdfBlobName, (await Fixture.DbContext.ScientificPublications.AsNoTracking().SingleAsync()).PdfBlobName);
    }

    [Fact]
    public async Task Update_RemovePdfAndUploadFile_ShouldReturnBadRequest()
    {
        var item = await AddPublicationWithPdfAsync(Status.Draft, 1, "conflict", url: "https://example.com/paper");
        using var form = Form("Title", "Description", Status.Draft, url: "https://example.com/paper", file: PdfBytes, removePdf: true);

        var response = await Fixture.HttpClient.PutAsync($"{BaseUrl}/{item.Id}", form);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Update_ClearingOnlyUrlOfUrlOnlyPublication_ShouldReturnBadRequest()
    {
        var item = await AddPublicationAsync(Status.Draft, priority: 1);
        using var form = Form("Title", "Description", Status.Draft);

        var response = await Fixture.HttpClient.PutAsync($"{BaseUrl}/{item.Id}", form);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(item.ExternalUrl, (await Fixture.DbContext.ScientificPublications.AsNoTracking().SingleAsync()).ExternalUrl);
    }

    [Fact]
    public async Task Update_InvalidReplacementPdf_ShouldReturnBadRequestAndKeepStoredPdf()
    {
        var item = await AddPublicationWithPdfAsync(Status.Draft, 1, "safe");
        using var form = Form("Title", "Description", Status.Draft, file: "not a pdf"u8.ToArray());

        var response = await Fixture.HttpClient.PutAsync($"{BaseUrl}/{item.Id}", form);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        await Fixture.ProcessPendingStorageOperationsAsync();
        Assert.True(File.Exists(Path.Combine(Fixture.PdfEnvironmentVariables.FullPath, item.PdfBlobName!)));
        Assert.Equal(item.PdfBlobName, (await Fixture.DbContext.ScientificPublications.AsNoTracking().SingleAsync()).PdfBlobName);
    }

    [Fact]
    public async Task Update_MissingPublication_ShouldReturnNotFound()
    {
        using var form = Form("Title", "Description", Status.Draft, url: "https://example.com");

        var response = await Fixture.HttpClient.PutAsync($"{BaseUrl}/{long.MaxValue}", form);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Delete_ShouldRemovePublicationRenumberAndDeleteFile()
    {
        var first = await AddPublicationWithPdfAsync(Status.Published, 1, "first");
        var second = await AddPublicationAsync(Status.Published, priority: 2);
        var path = Path.Combine(Fixture.PdfEnvironmentVariables.FullPath, first.PdfBlobName!);

        var response = await Fixture.HttpClient.DeleteAsync($"{BaseUrl}/{first.Id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        await Fixture.ProcessPendingStorageOperationsAsync();
        Assert.False(File.Exists(path));
        Assert.False(await Fixture.DbContext.ScientificPublications.AnyAsync(i => i.Id == first.Id));
        Assert.Equal(1, (await Fixture.DbContext.ScientificPublications.AsNoTracking().SingleAsync(i => i.Id == second.Id)).Priority);
    }

    [Fact]
    public async Task Delete_MissingPublication_ShouldReturnNotFound()
    {
        var response = await Fixture.HttpClient.DeleteAsync($"{BaseUrl}/{long.MaxValue}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task UpdateStatus_ShouldPublishAndUnpublish_AndAffectPublicList()
    {
        var item = await AddPublicationAsync(Status.Draft, priority: 1);
        using var anonymousClient = Fixture.Factory.CreateClient();

        var publish = await Fixture.HttpClient.PutAsJsonAsync(
            $"{BaseUrl}/{item.Id}/status", new UpdateScientificPublicationStatusDto { Status = Status.Published });
        var afterPublish = await anonymousClient.GetFromJsonAsync<List<PublishedScientificPublicationDto>>(PublishedUrl);
        var unpublish = await Fixture.HttpClient.PutAsJsonAsync(
            $"{BaseUrl}/{item.Id}/status", new UpdateScientificPublicationStatusDto { Status = Status.Draft });
        var afterUnpublish = await anonymousClient.GetFromJsonAsync<List<PublishedScientificPublicationDto>>(PublishedUrl);

        Assert.Equal(HttpStatusCode.OK, publish.StatusCode);
        Assert.Equal(Status.Published, (await publish.Content.ReadFromJsonAsync<ScientificPublicationDto>())!.Status);
        Assert.Equal([item.Id], afterPublish!.Select(i => i.Id));
        Assert.Equal(HttpStatusCode.OK, unpublish.StatusCode);
        Assert.Empty(afterUnpublish!);
    }

    [Fact]
    public async Task UpdateStatus_InvalidStatusOrMissingPublication_ShouldFail()
    {
        var item = await AddPublicationAsync(Status.Draft, priority: 1);

        var invalid = await Fixture.HttpClient.PutAsJsonAsync($"{BaseUrl}/{item.Id}/status", new { Status = 99 });
        var missing = await Fixture.HttpClient.PutAsJsonAsync(
            $"{BaseUrl}/{long.MaxValue}/status", new UpdateScientificPublicationStatusDto { Status = Status.Published });

        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
    }

    [Fact]
    public async Task Reorder_ShouldChangeOrderOfPublicList()
    {
        var first = await AddPublicationAsync(Status.Published, priority: 1);
        var second = await AddPublicationAsync(Status.Published, priority: 2);

        var response = await Fixture.HttpClient.PutAsJsonAsync(
            $"{BaseUrl}/reorder", new ReorderScientificPublicationsDto { OrderedIds = [second.Id, first.Id] });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var anonymousClient = Fixture.Factory.CreateClient();
        var items = await anonymousClient.GetFromJsonAsync<List<PublishedScientificPublicationDto>>(PublishedUrl);
        Assert.Equal([second.Id, first.Id], items!.Select(i => i.Id));
    }

    [Fact]
    public async Task Reorder_DuplicateIds_ShouldReturnBadRequest()
    {
        var first = await AddPublicationAsync(Status.Published, priority: 1);

        var response = await Fixture.HttpClient.PutAsJsonAsync(
            $"{BaseUrl}/reorder", new ReorderScientificPublicationsDto { OrderedIds = [first.Id, first.Id] });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task GetPublished_Anonymous_ShouldReturnOnlyPublishedInPriorityOrder()
    {
        var second = await AddPublicationAsync(Status.Published, priority: 2);
        var first = await AddPublicationWithPdfAsync(Status.Published, 1, "published");
        var draft = await AddPublicationAsync(Status.Draft, priority: 3);

        using var anonymousClient = Fixture.Factory.CreateClient();
        var response = await anonymousClient.GetAsync(PublishedUrl);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var items = await response.Content.ReadFromJsonAsync<List<PublishedScientificPublicationDto>>();
        Assert.Equal([first.Id, second.Id], items!.Select(i => i.Id));
        Assert.DoesNotContain(items, i => i.Id == draft.Id);
        Assert.True(items[0].HasPdf);
        Assert.Equal($"{BaseUrl}/{first.Id}/file", items[0].PdfUrl);
        Assert.False(items[1].HasPdf);
        Assert.Equal(second.ExternalUrl, items[1].ExternalUrl);
    }

    [Fact]
    public async Task GetPublished_WithLanguage_ShouldReturnOnlyRequestedTranslation()
    {
        var item = await AddPublicationAsync(Status.Published, priority: 1);
        var english = await Fixture.DbContext.LocalizationLanguages.AsNoTracking().FirstAsync(l => l.Code == "en");
        var other = new LocalizationLanguage { Code = "pl", Name = "Polish", CreatedAt = DateTimeOffset.UtcNow };
        Fixture.DbContext.LocalizationLanguages.Add(other);
        await Fixture.DbContext.SaveChangesAsync();
        Fixture.DbContext.ScientificPublicationLocalizations.AddRange(
            NewLocalization(item.Id, english.Id, "English title"),
            NewLocalization(item.Id, other.Id, "Polish title"));
        await Fixture.DbContext.SaveChangesAsync();

        using var anonymousClient = Fixture.Factory.CreateClient();
        var filtered = await anonymousClient.GetFromJsonAsync<List<PublishedScientificPublicationDto>>(
            $"{PublishedUrl}?languageId={english.Id}");
        var all = await anonymousClient.GetFromJsonAsync<List<PublishedScientificPublicationDto>>(PublishedUrl);

        var localization = Assert.Single(Assert.Single(filtered!).Localizations);
        Assert.Equal("English title", localization.Title);
        Assert.Equal(2, Assert.Single(all!).Localizations.Count);
    }

    [Fact]
    public async Task GetFile_Public_ShouldServePdfOfPublishedPublication()
    {
        var item = await AddPublicationWithPdfAsync(Status.Published, 1, "public");
        using var anonymousClient = Fixture.Factory.CreateClient();

        var response = await anonymousClient.GetAsync($"{BaseUrl}/{item.Id}/file");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/pdf", response.Content.Headers.ContentType!.MediaType);
        Assert.Equal(PdfBytes, await response.Content.ReadAsByteArrayAsync());
    }

    [Fact]
    public async Task GetFile_Public_ShouldNotServeDraftOrUrlOnlyPublication()
    {
        var draft = await AddPublicationWithPdfAsync(Status.Draft, 1, "draft");
        var urlOnly = await AddPublicationAsync(Status.Published, priority: 2);
        using var anonymousClient = Fixture.Factory.CreateClient();

        var draftResponse = await anonymousClient.GetAsync($"{BaseUrl}/{draft.Id}/file");
        var urlOnlyResponse = await anonymousClient.GetAsync($"{BaseUrl}/{urlOnly.Id}/file");
        var missingResponse = await anonymousClient.GetAsync($"{BaseUrl}/{long.MaxValue}/file");

        Assert.Equal(HttpStatusCode.NotFound, draftResponse.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, urlOnlyResponse.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, missingResponse.StatusCode);
    }

    [Fact]
    public async Task GetFile_Admin_ShouldServePdfOfDraftPublication()
    {
        var item = await AddPublicationWithPdfAsync(Status.Draft, 1, "admin");

        var response = await Fixture.HttpClient.GetAsync($"{BaseUrl}/admin/{item.Id}/file");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(PdfBytes, await response.Content.ReadAsByteArrayAsync());
    }

    [Theory]
    [InlineData("GET", BaseUrl)]
    [InlineData("GET", BaseUrl + "/1")]
    [InlineData("GET", BaseUrl + "/admin/1/file")]
    [InlineData("POST", BaseUrl)]
    [InlineData("PUT", BaseUrl + "/1")]
    [InlineData("PUT", BaseUrl + "/1/status")]
    [InlineData("DELETE", BaseUrl + "/1")]
    [InlineData("PUT", BaseUrl + "/reorder")]
    public async Task AdminEndpoints_Anonymous_ShouldReturnUnauthorized(string method, string url)
    {
        using var anonymousClient = Fixture.Factory.CreateClient();
        using var request = new HttpRequestMessage(new HttpMethod(method), url)
        {
            Content = method is "POST" or "PUT" ? ContentFor(url) : null
        };

        var response = await anonymousClient.SendAsync(request);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task AnonymousCreateWithValidData_ShouldNotPersistAnything()
    {
        using var anonymousClient = Fixture.Factory.CreateClient();
        using var form = Form("Title", "Description", Status.Published, url: "https://example.com", file: PdfBytes);

        var response = await anonymousClient.PostAsync(BaseUrl, form);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.False(await Fixture.DbContext.ScientificPublications.AnyAsync());
        Assert.Empty(Directory.GetFiles(Fixture.PdfEnvironmentVariables.FullPath));
    }

    private static ScientificPublicationLocalization NewLocalization(long entityId, long languageId, string title) =>
        new()
        {
            EntityId = entityId,
            LanguageId = languageId,
            Title = title,
            Description = "Translated description",
            CreatedAt = DateTimeOffset.UtcNow
        };

    // Item create/update consume multipart; status and reorder consume JSON.
    private static HttpContent ContentFor(string url) =>
        url.EndsWith("/status", StringComparison.Ordinal) || url.EndsWith("/reorder", StringComparison.Ordinal)
            ? JsonContent.Create(new { })
            : Form("Title", "Description", Status.Draft, url: "https://example.com");

    private static MultipartFormDataContent Form(
        string title,
        string description,
        Status status,
        string? url = null,
        byte[] file = null!,
        string fileName = "paper.pdf",
        string contentType = "application/pdf",
        bool removePdf = false)
    {
        var form = new MultipartFormDataContent
        {
            { new StringContent(title), "Title" },
            { new StringContent(description), "Description" },
            { new StringContent(((int)status).ToString(CultureInfo.InvariantCulture)), "Status" },
            { new StringContent(removePdf ? "true" : "false"), "RemovePdf" }
        };

        if (url is not null)
        {
            form.Add(new StringContent(url), "ExternalUrl");
        }

        if (file is not null)
        {
            var content = new ByteArrayContent(file);
            content.Headers.ContentType = new MediaTypeHeaderValue(contentType);
            form.Add(content, "File", fileName);
        }

        return form;
    }

    private async Task<ScientificPublication> AddPublicationAsync(Status status, long priority)
    {
        var item = new ScientificPublication
        {
            Title = $"Publication {priority}",
            Description = "Short description",
            ExternalUrl = $"https://example.com/{Guid.NewGuid():N}",
            Status = status,
            Priority = priority,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };

        await Fixture.DbContext.ScientificPublications.AddAsync(item);
        await Fixture.DbContext.SaveChangesAsync();
        Fixture.DbContext.ChangeTracker.Clear();
        return item;
    }

    private async Task<ScientificPublication> AddPublicationWithPdfAsync(
        Status status,
        long priority,
        string name,
        string? url = null)
    {
        var blobName = $"{name}-{Guid.NewGuid():N}.pdf";
        await File.WriteAllBytesAsync(Path.Combine(Fixture.PdfEnvironmentVariables.FullPath, blobName), PdfBytes);
        var item = new ScientificPublication
        {
            Title = $"Publication {priority}",
            Description = "Short description",
            PdfBlobName = blobName,
            PdfFileName = $"{name}.pdf",
            PdfFileSizeBytes = PdfBytes.Length,
            ExternalUrl = url,
            Status = status,
            Priority = priority,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };

        await Fixture.DbContext.ScientificPublications.AddAsync(item);
        await Fixture.DbContext.SaveChangesAsync();
        Fixture.DbContext.ChangeTracker.Clear();
        return item;
    }
}

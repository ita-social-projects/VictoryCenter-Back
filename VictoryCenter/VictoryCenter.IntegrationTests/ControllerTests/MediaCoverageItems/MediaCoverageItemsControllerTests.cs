using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using VictoryCenter.BLL.DTOs.Admin.MediaCoverageItems;
using VictoryCenter.BLL.DTOs.Public.MediaCoverageItems;
using VictoryCenter.DAL.Entities;
using VictoryCenter.DAL.Enums;
using VictoryCenter.IntegrationTests.Utils;
using VictoryCenter.IntegrationTests.Utils.DbFixture;

namespace VictoryCenter.IntegrationTests.ControllerTests.MediaCoverageItems;

public class MediaCoverageItemsControllerTests : BaseTestClass
{
    private const string BaseUrl = "/api/MediaCoverageItems";
    private const string PublishedUrl = "/api/MediaCoverageItems/published";

    public MediaCoverageItemsControllerTests(IntegrationTestDbFixture fixture)
        : base(fixture)
    {
    }

    [Fact]
    public async Task Create_ValidRequest_ShouldPersistItemAtEndOfOrder()
    {
        var image = await AddImageAsync();
        await AddItemAsync(image, Status.Published, priority: 1);

        var response = await Fixture.HttpClient.PostAsJsonAsync(BaseUrl, new CreateMediaCoverageItemDto
        {
            ImageId = image.Id,
            ExternalUrl = "  https://news.example.com/story  ",
            AltText = " News outlet logo ",
            Status = Status.Draft
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<MediaCoverageItemDto>();
        Assert.NotNull(created);
        Assert.Equal("https://news.example.com/story", created.ExternalUrl);
        Assert.Equal("News outlet logo", created.AltText);
        Assert.Equal(image.Id, created.Image.Id);
        Assert.Equal(2, created.Priority);
    }

    [Theory]
    [InlineData("javascript:alert(1)")]
    [InlineData("ftp://example.com/file")]
    [InlineData("not a url")]
    public async Task Create_UnsafeUrl_ShouldReturnBadRequest(string url)
    {
        var image = await AddImageAsync();

        var response = await Fixture.HttpClient.PostAsJsonAsync(BaseUrl, new CreateMediaCoverageItemDto
        {
            ImageId = image.Id,
            ExternalUrl = url,
            AltText = "Alt",
            Status = Status.Draft
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.False(await Fixture.DbContext.MediaCoverageItems.AnyAsync());
    }

    [Fact]
    public async Task Create_WithoutImage_ShouldReturnBadRequest()
    {
        var response = await Fixture.HttpClient.PostAsJsonAsync(BaseUrl, new CreateMediaCoverageItemDto
        {
            ExternalUrl = "https://example.com",
            AltText = "Alt",
            Status = Status.Draft
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Create_NonExistingImage_ShouldReturnNotFound()
    {
        var response = await Fixture.HttpClient.PostAsJsonAsync(BaseUrl, new CreateMediaCoverageItemDto
        {
            ImageId = long.MaxValue,
            ExternalUrl = "https://example.com",
            AltText = "Alt",
            Status = Status.Draft
        });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetById_ExistingItem_ShouldReturnItem()
    {
        var item = await AddItemAsync(await AddImageAsync(), Status.Draft, priority: 1);

        var response = await Fixture.HttpClient.GetAsync($"{BaseUrl}/{item.Id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var dto = await response.Content.ReadFromJsonAsync<MediaCoverageItemDto>();
        Assert.Equal(item.ExternalUrl, dto!.ExternalUrl);
        Assert.Equal(Status.Draft, dto.Status);
    }

    [Fact]
    public async Task GetById_MissingItem_ShouldReturnNotFound()
    {
        var response = await Fixture.HttpClient.GetAsync($"{BaseUrl}/{long.MaxValue}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Update_ReplaceImageAndUrl_ShouldPersistChangesAndKeepOldImage()
    {
        var oldImage = await AddImageAsync("old");
        var newImage = await AddImageAsync("new");
        var item = await AddItemAsync(oldImage, Status.Draft, priority: 1);

        var response = await Fixture.HttpClient.PutAsJsonAsync($"{BaseUrl}/{item.Id}", new UpdateMediaCoverageItemDto
        {
            ImageId = newImage.Id,
            ExternalUrl = "https://example.com/updated",
            AltText = "Updated alt",
            Status = Status.Published
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var stored = await Fixture.DbContext.MediaCoverageItems.AsNoTracking().SingleAsync(i => i.Id == item.Id);
        Assert.Equal(newImage.Id, stored.ImageId);
        Assert.Equal("https://example.com/updated", stored.ExternalUrl);
        Assert.Equal(Status.Published, stored.Status);
        Assert.True(await Fixture.DbContext.Images.AnyAsync(i => i.Id == oldImage.Id));
    }

    [Fact]
    public async Task Delete_ExistingItem_ShouldRemoveItemRenumberAndKeepImage()
    {
        var image = await AddImageAsync();
        var first = await AddItemAsync(image, Status.Published, priority: 1);
        var second = await AddItemAsync(image, Status.Published, priority: 2);

        var response = await Fixture.HttpClient.DeleteAsync($"{BaseUrl}/{first.Id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.False(await Fixture.DbContext.MediaCoverageItems.AnyAsync(i => i.Id == first.Id));
        var remaining = await Fixture.DbContext.MediaCoverageItems.AsNoTracking().SingleAsync(i => i.Id == second.Id);
        Assert.Equal(1, remaining.Priority);
        Assert.True(await Fixture.DbContext.Images.AnyAsync(i => i.Id == image.Id));
    }

    [Fact]
    public async Task Reorder_ShouldChangePublicOrder()
    {
        var image = await AddImageAsync();
        var first = await AddItemAsync(image, Status.Published, priority: 1);
        var second = await AddItemAsync(image, Status.Published, priority: 2);

        var response = await Fixture.HttpClient.PutAsJsonAsync(
            $"{BaseUrl}/reorder",
            new ReorderMediaCoverageItemsDto { OrderedIds = [second.Id, first.Id] });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var anonymousClient = Fixture.Factory.CreateClient();
        var items = await anonymousClient.GetFromJsonAsync<List<PublishedMediaCoverageItemDto>>(PublishedUrl);
        Assert.Equal([second.Id, first.Id], items!.Select(i => i.Id));
    }

    [Fact]
    public async Task GetPublished_Anonymous_ShouldReturnOnlyPublishedInPriorityOrder()
    {
        var image = await AddImageAsync();
        var second = await AddItemAsync(image, Status.Published, priority: 2);
        var first = await AddItemAsync(image, Status.Published, priority: 1);
        var draft = await AddItemAsync(image, Status.Draft, priority: 3);

        using var anonymousClient = Fixture.Factory.CreateClient();
        var response = await anonymousClient.GetAsync(PublishedUrl);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var items = await response.Content.ReadFromJsonAsync<List<PublishedMediaCoverageItemDto>>();
        Assert.NotNull(items);
        Assert.Equal([first.Id, second.Id], items.Select(i => i.Id));
        Assert.DoesNotContain(items, i => i.Id == draft.Id);
        Assert.All(items, i => Assert.Equal(image.Id, i.Image.Id));
    }

    [Theory]
    [InlineData("GET", BaseUrl)]
    [InlineData("GET", BaseUrl + "/1")]
    [InlineData("POST", BaseUrl)]
    [InlineData("PUT", BaseUrl + "/1")]
    [InlineData("DELETE", BaseUrl + "/1")]
    [InlineData("PUT", BaseUrl + "/reorder")]
    public async Task AdminEndpoints_Anonymous_ShouldReturnUnauthorized(string method, string url)
    {
        using var anonymousClient = Fixture.Factory.CreateClient();
        using var request = new HttpRequestMessage(new HttpMethod(method), url)
        {
            Content = method is "POST" or "PUT" ? JsonContent.Create(new { }) : null
        };

        var response = await anonymousClient.SendAsync(request);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private async Task<Image> AddImageAsync(string blobName = "media-coverage")
    {
        var image = new Image { BlobName = $"{blobName}-{Guid.NewGuid():N}", MimeType = "image/png" };
        await Fixture.DbContext.Images.AddAsync(image);
        await Fixture.DbContext.SaveChangesAsync();
        return image;
    }

    private async Task<MediaCoverageItem> AddItemAsync(Image image, Status status, long priority)
    {
        var item = new MediaCoverageItem
        {
            ImageId = image.Id,
            ExternalUrl = $"https://example.com/{Guid.NewGuid():N}",
            AltText = "Outlet logo",
            Status = status,
            Priority = priority,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };

        await Fixture.DbContext.MediaCoverageItems.AddAsync(item);
        await Fixture.DbContext.SaveChangesAsync();
        Fixture.DbContext.ChangeTracker.Clear();
        return item;
    }
}

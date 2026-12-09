using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using VictoryCenter.BLL.Constants;
using VictoryCenter.BLL.DTOs.Admin.EventsPage;
using VictoryCenter.BLL.DTOs.Concurrency.WebSocket;
using VictoryCenter.BLL.Interfaces.Concurrency;
using VictoryCenter.DAL.Entities.Localization;
using VictoryCenter.DAL.Enums;
using VictoryCenter.IntegrationTests.Utils;
using VictoryCenter.IntegrationTests.Utils.DbFixture;

namespace VictoryCenter.IntegrationTests.ControllerTests.EventsPage;

public class EventsPageControllerTests : BaseTestClass
{
    private const string Endpoint = "/api/EventsPage";

    public EventsPageControllerTests(IntegrationTestDbFixture fixture)
        : base(fixture)
    {
    }

    [Fact]
    public async Task Get_AuthorizedRequest_ReturnsSeededIntroSection()
    {
        // Act
        var response = await Fixture.HttpClient.GetAsync(Endpoint);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var dto = await response.Content.ReadFromJsonAsync<EventsIntroSectionDto>(JsonOptions);
        Assert.NotNull(dto);
        Assert.Equal("<p>Що відбувалось</p>", dto.EventsBlockTitle);
        Assert.Equal(
            "<p>Цей розділ — про ті моменти, коли те, у що ми віримо, стає реальністю. Тут ти знайдеш все: від маленьких зустрічей до великих відкриттів, від перших кроків дітей у стайні до глибоких переживань ветеранів у сідлі.</p>",
            dto.PageDescription);
        Assert.Single(await Fixture.DbContext.EventsIntroSections.AsNoTracking().ToListAsync());
    }

    [Fact]
    public async Task Put_AuthorizedRequests_UpdateOnlyTheirOwnField()
    {
        // Arrange
        var original = await Fixture.DbContext.EventsIntroSections.SingleAsync();
        const string newDescription = "<p>Updated description</p>";
        const string newTitle = "<p>Updated title</p>";

        // Act
        var descriptionResponse = await Fixture.HttpClient.PutAsJsonAsync(
            $"{Endpoint}/description",
            new UpdateEventsPageDescriptionDto { PageDescription = newDescription });

        // Assert
        Assert.Equal(HttpStatusCode.OK, descriptionResponse.StatusCode);
        Fixture.DbContext.ChangeTracker.Clear();
        var afterDescriptionUpdate = await Fixture.DbContext.EventsIntroSections.SingleAsync();
        Assert.Equal(newDescription, afterDescriptionUpdate.PageDescription);
        Assert.Equal(original.EventsBlockTitle, afterDescriptionUpdate.EventsBlockTitle);

        // Act
        var titleResponse = await Fixture.HttpClient.PutAsJsonAsync(
            $"{Endpoint}/events-block-title",
            new UpdateEventsBlockTitleDto { EventsBlockTitle = newTitle });

        // Assert
        Assert.Equal(HttpStatusCode.OK, titleResponse.StatusCode);
        Fixture.DbContext.ChangeTracker.Clear();
        var afterTitleUpdate = await Fixture.DbContext.EventsIntroSections.SingleAsync();
        Assert.Equal(newTitle, afterTitleUpdate.EventsBlockTitle);
        Assert.Equal(newDescription, afterTitleUpdate.PageDescription);
    }

    [Fact]
    public async Task Put_WithoutContentLock_ReturnsLockedAndDoesNotPersist()
    {
        var originalDescription = await Fixture.DbContext.EventsIntroSections
            .Select(section => section.PageDescription)
            .SingleAsync();
        using var clientWithoutLock = Fixture.Factory.CreateClient();
        clientWithoutLock.DefaultRequestHeaders.Authorization = Fixture.HttpClient.DefaultRequestHeaders.Authorization;

        var response = await clientWithoutLock.PutAsJsonAsync(
            $"{Endpoint}/description",
            new UpdateEventsPageDescriptionDto { PageDescription = "<p>Must not persist</p>" });

        Assert.Equal(HttpStatusCode.Locked, response.StatusCode);
        Fixture.DbContext.ChangeTracker.Clear();
        Assert.Equal(
            originalDescription,
            await Fixture.DbContext.EventsIntroSections.Select(section => section.PageDescription).SingleAsync());
    }

    [Fact]
    public async Task Put_WithLockOwnedByAnotherAdmin_ReturnsLocked()
    {
        const string connectionId = "foreign-admin-connection";
        var resource = new ContentLockResourceDto
        {
            ResourceType = ContentLockConstants.EventsPageResourceType,
            ResourceId = 1,
        };
        var manager = Fixture.Factory.Services.GetRequiredService<IContentLockManager>();
        var acquisition = manager.Acquire(resource, "another-admin@example.test", connectionId);
        Assert.True(acquisition.Acquired);

        using var client = Fixture.Factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = Fixture.HttpClient.DefaultRequestHeaders.Authorization;
        using var request = new HttpRequestMessage(HttpMethod.Put, $"{Endpoint}/description")
        {
            Content = JsonContent.Create(new UpdateEventsPageDescriptionDto
            {
                PageDescription = "<p>Must not persist</p>",
            }),
        };
        request.Headers.Add(ContentLockConstants.LockIdHeader, acquisition.LockId);
        request.Headers.Add(ContentLockConstants.ConnectionIdHeader, connectionId);

        try
        {
            var response = await client.SendAsync(request);
            Assert.Equal(HttpStatusCode.Locked, response.StatusCode);
        }
        finally
        {
            manager.Release(acquisition.LockId!, resource, "another-admin@example.test", connectionId);
        }
    }

    [Fact]
    public async Task Put_WithUnsafeHtml_StoresSanitizedContent()
    {
        // Act
        var descriptionResponse = await Fixture.HttpClient.PutAsJsonAsync(
            $"{Endpoint}/description",
            new UpdateEventsPageDescriptionDto
            {
                PageDescription = "<p onclick=\"alert(1)\"><strong>Safe</strong> description<script>alert(1)</script><img src=x onerror=alert(1)></p>"
            });
        var titleResponse = await Fixture.HttpClient.PutAsJsonAsync(
            $"{Endpoint}/events-block-title",
            new UpdateEventsBlockTitleDto { EventsBlockTitle = "<p><a href=\"javascript:alert(1)\">Safe title</a></p>" });

        // Assert
        Assert.Equal(HttpStatusCode.OK, descriptionResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, titleResponse.StatusCode);
        Fixture.DbContext.ChangeTracker.Clear();
        var stored = await Fixture.DbContext.EventsIntroSections.SingleAsync();
        Assert.Equal("<p><strong>Safe</strong> description</p>", stored.PageDescription);
        Assert.Equal("<p>Safe title</p>", stored.EventsBlockTitle);
    }

    [Fact]
    public async Task Put_WithSafeLink_StoresLinkAndReturnsItFromGet()
    {
        // Arrange
        const string description =
            "<p>Visit <a href=\"https://example.com\" target=\"_blank\" rel=\"noopener noreferrer\">example</a> today</p>";

        // Act
        var putResponse = await Fixture.HttpClient.PutAsJsonAsync(
            $"{Endpoint}/description",
            new UpdateEventsPageDescriptionDto { PageDescription = description });
        var getResponse = await Fixture.HttpClient.GetAsync(Endpoint);

        // Assert
        Assert.Equal(HttpStatusCode.OK, putResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
        var dto = await getResponse.Content.ReadFromJsonAsync<EventsIntroSectionDto>(JsonOptions);
        Assert.NotNull(dto);
        Assert.Equal(description, dto.PageDescription);
    }

    [Fact]
    public async Task Put_WithLinkWithoutTargetAndRel_StoresLinkWithForcedAttributes()
    {
        // Act
        var response = await Fixture.HttpClient.PutAsJsonAsync(
            $"{Endpoint}/events-block-title",
            new UpdateEventsBlockTitleDto
            {
                EventsBlockTitle = "<p><a href=\"https://example.com\" target=\"_self\" onclick=\"alert(1)\">Safe title</a></p>"
            });

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Fixture.DbContext.ChangeTracker.Clear();
        var stored = await Fixture.DbContext.EventsIntroSections.SingleAsync();
        Assert.Equal(
            "<p><a href=\"https://example.com\" target=\"_blank\" rel=\"noopener noreferrer\">Safe title</a></p>",
            stored.EventsBlockTitle);
    }

    [Fact]
    public async Task Post_AuthorizedRequests_ToggleVisibility()
    {
        // Arrange
        var original = await Fixture.DbContext.EventsIntroSections.SingleAsync();
        var originalTitleVisibility = original.IsEventsBlockTitleHidden;
        var originalDescriptionVisibility = original.IsPageDescriptionHidden;

        // Act
        var titleResponse = await Fixture.HttpClient.PostAsync($"{Endpoint}/events-block-title/toggle-visibility", null);

        // Assert
        Assert.Equal(HttpStatusCode.OK, titleResponse.StatusCode);
        Fixture.DbContext.ChangeTracker.Clear();
        var afterTitleToggle = await Fixture.DbContext.EventsIntroSections.SingleAsync();
        Assert.Equal(!originalTitleVisibility, afterTitleToggle.IsEventsBlockTitleHidden);
        Assert.Equal(originalDescriptionVisibility, afterTitleToggle.IsPageDescriptionHidden);

        // Act
        var descriptionResponse = await Fixture.HttpClient.PostAsync($"{Endpoint}/description/toggle-visibility", null);

        // Assert
        Assert.Equal(HttpStatusCode.OK, descriptionResponse.StatusCode);
        Fixture.DbContext.ChangeTracker.Clear();
        var afterDescriptionToggle = await Fixture.DbContext.EventsIntroSections.SingleAsync();
        Assert.Equal(!originalTitleVisibility, afterDescriptionToggle.IsEventsBlockTitleHidden);
        Assert.Equal(!originalDescriptionVisibility, afterDescriptionToggle.IsPageDescriptionHidden);
    }

    [Fact]
    public async Task Requests_WithoutAuthorization_ReturnUnauthorized()
    {
        // Arrange
        using var anonymousClient = Fixture.Factory.CreateClient();

        // Act
        var getResponse = await anonymousClient.GetAsync(Endpoint);
        var descriptionResponse = await anonymousClient.PutAsJsonAsync(
            $"{Endpoint}/description",
            new UpdateEventsPageDescriptionDto { PageDescription = "<p>Unauthorized</p>" });
        var titleResponse = await anonymousClient.PutAsJsonAsync(
            $"{Endpoint}/events-block-title",
            new UpdateEventsBlockTitleDto { EventsBlockTitle = "<p>Unauthorized</p>" });
        var toggleTitleResponse = await anonymousClient.PostAsync($"{Endpoint}/events-block-title/toggle-visibility", null);
        var toggleDescResponse = await anonymousClient.PostAsync($"{Endpoint}/description/toggle-visibility", null);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, getResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, descriptionResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, titleResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, toggleTitleResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, toggleDescResponse.StatusCode);
    }

    [Fact]
    public async Task Put_WithInvalidContent_ReturnsBadRequest()
    {
        // Act
        var emptyTitleResponse = await Fixture.HttpClient.PutAsJsonAsync(
            $"{Endpoint}/events-block-title",
            new UpdateEventsBlockTitleDto { EventsBlockTitle = "<p> </p>" });
        var shortTitleResponse = await Fixture.HttpClient.PutAsJsonAsync(
            $"{Endpoint}/events-block-title",
            new UpdateEventsBlockTitleDto { EventsBlockTitle = $"<p>{new string('a', EventsPageConstants.EventsBlockTitleMinLength - 1)}</p>" });
        var longTitleResponse = await Fixture.HttpClient.PutAsJsonAsync(
            $"{Endpoint}/events-block-title",
            new UpdateEventsBlockTitleDto { EventsBlockTitle = $"<p>{new string('a', EventsPageConstants.EventsBlockTitleMaxLength + 1)}</p>" });
        var emptyDescriptionResponse = await Fixture.HttpClient.PutAsJsonAsync(
            $"{Endpoint}/description",
            new UpdateEventsPageDescriptionDto { PageDescription = "<p> </p>" });
        var shortDescriptionResponse = await Fixture.HttpClient.PutAsJsonAsync(
            $"{Endpoint}/description",
            new UpdateEventsPageDescriptionDto { PageDescription = $"<p>{new string('a', EventsPageConstants.PageDescriptionMinLength - 1)}</p>" });
        var longDescriptionResponse = await Fixture.HttpClient.PutAsJsonAsync(
            $"{Endpoint}/description",
            new UpdateEventsPageDescriptionDto { PageDescription = $"<p>{new string('a', EventsPageConstants.PageDescriptionMaxLength + 1)}</p>" });

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, emptyTitleResponse.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, shortTitleResponse.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, longTitleResponse.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, emptyDescriptionResponse.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, shortDescriptionResponse.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, longDescriptionResponse.StatusCode);
    }

    [Fact]
    public async Task Put_WithBoundaryLengthContent_ReturnsOk()
    {
        // Act
        var minTitleResponse = await Fixture.HttpClient.PutAsJsonAsync(
            $"{Endpoint}/events-block-title",
            new UpdateEventsBlockTitleDto { EventsBlockTitle = $"<p>{new string('a', EventsPageConstants.EventsBlockTitleMinLength)}</p>" });
        var maxTitleResponse = await Fixture.HttpClient.PutAsJsonAsync(
            $"{Endpoint}/events-block-title",
            new UpdateEventsBlockTitleDto { EventsBlockTitle = $"<p>{new string('a', EventsPageConstants.EventsBlockTitleMaxLength)}</p>" });
        var minDescriptionResponse = await Fixture.HttpClient.PutAsJsonAsync(
            $"{Endpoint}/description",
            new UpdateEventsPageDescriptionDto { PageDescription = $"<p>{new string('a', EventsPageConstants.PageDescriptionMinLength)}</p>" });
        var maxDescriptionResponse = await Fixture.HttpClient.PutAsJsonAsync(
            $"{Endpoint}/description",
            new UpdateEventsPageDescriptionDto { PageDescription = $"<p>{new string('a', EventsPageConstants.PageDescriptionMaxLength)}</p>" });

        // Assert
        Assert.Equal(HttpStatusCode.OK, minTitleResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, maxTitleResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, minDescriptionResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, maxDescriptionResponse.StatusCode);
    }

    [Fact]
    public async Task Put_AuthorizedRequests_MarkExistingLocalizationsOutdated()
    {
        // Arrange
        var section = await Fixture.DbContext.EventsIntroSections.SingleAsync();
        var language = await Fixture.DbContext.LocalizationLanguages.FirstAsync();
        Fixture.DbContext.EventsIntroSectionLocalizations.Add(new EventsIntroSectionLocalization
        {
            EntityId = section.Id,
            LanguageId = language.Id,
            EventsBlockTitle = "<p>Translated title</p>",
            PageDescription = "<p>Translated description</p>",
            TranslationStatus = TranslationStatus.Relevant,
        });
        await Fixture.DbContext.SaveChangesAsync();
        Fixture.DbContext.ChangeTracker.Clear();

        // Act
        var descriptionResponse = await Fixture.HttpClient.PutAsJsonAsync(
            $"{Endpoint}/description",
            new UpdateEventsPageDescriptionDto { PageDescription = "<p>Updated description</p>" });

        // Assert
        Assert.Equal(HttpStatusCode.OK, descriptionResponse.StatusCode);
        Fixture.DbContext.ChangeTracker.Clear();
        var localization = await Fixture.DbContext.EventsIntroSectionLocalizations
            .SingleAsync(l => l.EntityId == section.Id && l.LanguageId == language.Id);
        Assert.Equal(TranslationStatus.Outdated, localization.TranslationStatus);
    }

    [Fact]
    public async Task Put_WithLeadingAndTrailingWhitespace_TrimsValuesBeforeSaving()
    {
        // Arrange
        const string description = "<p>Valid description</p>";
        const string title = "<p><strong>Valid title</strong></p>";

        // Act
        var descriptionResponse = await Fixture.HttpClient.PutAsJsonAsync(
            $"{Endpoint}/description",
            new UpdateEventsPageDescriptionDto { PageDescription = "<p>   Valid description   </p>" });
        var titleResponse = await Fixture.HttpClient.PutAsJsonAsync(
            $"{Endpoint}/events-block-title",
            new UpdateEventsBlockTitleDto { EventsBlockTitle = "<p><strong>   Valid title   </strong></p>" });

        // Assert
        Assert.Equal(HttpStatusCode.OK, descriptionResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, titleResponse.StatusCode);
        Fixture.DbContext.ChangeTracker.Clear();
        var section = await Fixture.DbContext.EventsIntroSections.SingleAsync();
        Assert.Equal(description, section.PageDescription);
        Assert.Equal(title, section.EventsBlockTitle);
    }

    [Fact]
    public async Task Put_WithHtmlEntitiesAtVisibleTextLimit_ReturnsOk()
    {
        // Act
        var descriptionResponse = await Fixture.HttpClient.PutAsJsonAsync(
            $"{Endpoint}/description",
            new UpdateEventsPageDescriptionDto
            {
                PageDescription = $"{new string('a', EventsPageConstants.PageDescriptionMaxLength - 1)}&amp;",
            });
        var titleResponse = await Fixture.HttpClient.PutAsJsonAsync(
            $"{Endpoint}/events-block-title",
            new UpdateEventsBlockTitleDto
            {
                EventsBlockTitle = $"{new string('a', EventsPageConstants.EventsBlockTitleMaxLength - 1)}&amp;",
            });

        // Assert
        Assert.Equal(HttpStatusCode.OK, descriptionResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, titleResponse.StatusCode);
    }

    [Fact]
    public async Task Requests_WhenSingletonIsMissing_ReturnNotFound()
    {
        // Arrange
        Fixture.DbContext.EventsIntroSections.RemoveRange(Fixture.DbContext.EventsIntroSections);
        await Fixture.DbContext.SaveChangesAsync();
        Fixture.DbContext.ChangeTracker.Clear();

        // Act
        var getResponse = await Fixture.HttpClient.GetAsync(Endpoint);
        var descriptionResponse = await Fixture.HttpClient.PutAsJsonAsync(
            $"{Endpoint}/description",
            new UpdateEventsPageDescriptionDto { PageDescription = "<p>Missing section</p>" });
        var titleResponse = await Fixture.HttpClient.PutAsJsonAsync(
            $"{Endpoint}/events-block-title",
            new UpdateEventsBlockTitleDto { EventsBlockTitle = "<p>Missing section</p>" });
        var toggleTitleResponse = await Fixture.HttpClient.PostAsync($"{Endpoint}/events-block-title/toggle-visibility", null);
        var toggleDescResponse = await Fixture.HttpClient.PostAsync($"{Endpoint}/description/toggle-visibility", null);

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, getResponse.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, descriptionResponse.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, titleResponse.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, toggleTitleResponse.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, toggleDescResponse.StatusCode);
    }
}

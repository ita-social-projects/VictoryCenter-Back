using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using VictoryCenter.BLL.DTOs.Common.SectionVisibility;
using VictoryCenter.DAL.Enums;
using VictoryCenter.IntegrationTests.Utils;
using VictoryCenter.IntegrationTests.Utils.DbFixture;

namespace VictoryCenter.IntegrationTests.ControllerTests.SectionVisibility;

public class SectionVisibilityControllerTests : BaseTestClass
{
    private const string Endpoint = "/api/SectionVisibility";

    private static readonly string[] HistoryPublicEndpoints = ["/api/History"];

    private static readonly string[] EventsPublicEndpoints =
        ["/api/EventsPage/public", "/api/EventNews/published", "/api/EventNews/published/some-slug"];

    public SectionVisibilityControllerTests(IntegrationTestDbFixture fixture)
        : base(fixture)
    {
        JsonOptions.Converters.Add(new JsonStringEnumConverter());
    }

    [Fact]
    public async Task Get_ByDefault_ReturnsEverySectionAsVisible()
    {
        var response = await Fixture.HttpClient.GetAsync(Endpoint);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var visibilities = await response.Content.ReadFromJsonAsync<List<SectionVisibilityDto>>(JsonOptions);
        Assert.NotNull(visibilities);
        Assert.Equal(Enum.GetValues<PublicSection>(), visibilities.Select(v => v.Section));
        Assert.All(visibilities, v => Assert.False(v.IsHidden));
    }

    [Fact]
    public async Task Get_IsAvailableAnonymously()
    {
        using var anonymousClient = Fixture.Factory.CreateClient();

        var response = await anonymousClient.GetAsync(Endpoint);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Put_HidingHistory_BlocksOnlyHistoryPublicEndpoints()
    {
        var response = await SetHiddenAsync("History", true);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var dto = await response.Content.ReadFromJsonAsync<SectionVisibilityDto>(JsonOptions);
        Assert.NotNull(dto);
        Assert.Equal(PublicSection.History, dto.Section);
        Assert.True(dto.IsHidden);

        foreach (var endpoint in HistoryPublicEndpoints)
        {
            Assert.Equal(HttpStatusCode.NotFound, (await Fixture.HttpClient.GetAsync(endpoint)).StatusCode);
        }

        Assert.Equal(HttpStatusCode.OK, (await Fixture.HttpClient.GetAsync("/api/History/admin")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Fixture.HttpClient.GetAsync("/api/EventsPage/public")).StatusCode);
        Assert.True(await IsHiddenAsync(PublicSection.History));
        Assert.False(await IsHiddenAsync(PublicSection.EventsAndNews));
    }

    [Fact]
    public async Task Put_HidingEventsAndNews_BlocksEventsPublicEndpoints()
    {
        await SetHiddenAsync("EventsAndNews", true);

        foreach (var endpoint in EventsPublicEndpoints)
        {
            Assert.Equal(HttpStatusCode.NotFound, (await Fixture.HttpClient.GetAsync(endpoint)).StatusCode);
        }

        Assert.Equal(HttpStatusCode.OK, (await Fixture.HttpClient.GetAsync("/api/EventsPage")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Fixture.HttpClient.GetAsync("/api/History")).StatusCode);
    }

    [Fact]
    public async Task Put_ShowingSectionAgain_RestoresPublicEndpoints()
    {
        await SetHiddenAsync("History", true);

        var response = await SetHiddenAsync("History", false);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Fixture.HttpClient.GetAsync("/api/History")).StatusCode);
        Assert.False(await IsHiddenAsync(PublicSection.History));
    }

    [Fact]
    public async Task Put_AnonymousRequest_ReturnsUnauthorized()
    {
        using var anonymousClient = Fixture.Factory.CreateClient();

        var response = await anonymousClient.PutAsJsonAsync($"{Endpoint}/History", new { isHidden = true });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.False(await IsHiddenAsync(PublicSection.History));
    }

    [Theory]
    [InlineData("UnknownSection")]
    [InlineData("999")]
    public async Task Put_UnknownSection_ReturnsBadRequest(string section)
    {
        var response = await SetHiddenAsync(section, true);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Put_WithoutIsHidden_ReturnsBadRequest()
    {
        var response = await Fixture.HttpClient.PutAsJsonAsync($"{Endpoint}/History", new { });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.False(await IsHiddenAsync(PublicSection.History));
    }

    private Task<HttpResponseMessage> SetHiddenAsync(string section, bool isHidden)
        => Fixture.HttpClient.PutAsJsonAsync($"{Endpoint}/{section}", new { isHidden });

    private async Task<bool> IsHiddenAsync(PublicSection section)
    {
        var visibilities = await Fixture.HttpClient.GetFromJsonAsync<List<SectionVisibilityDto>>(Endpoint, JsonOptions);
        return visibilities!.Single(v => v.Section == section).IsHidden;
    }
}

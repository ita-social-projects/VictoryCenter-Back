using System.Net;
using System.Net.Http.Json;

namespace VictoryCenter.IntegrationTests.ControllerTests;

internal static class LocalizationReadAssertions
{
    internal static async Task CheckAsync<T>(
        HttpClient anonymousClient,
        HttpClient adminClient,
        string baseUrl,
        long languageId,
        long draftId,
        long publishedId,
        Func<T, long> entityId,
        Func<T, string> translatedText,
        params long[] otherHiddenIds)
    {
        foreach (var hiddenId in otherHiddenIds.Prepend(draftId))
        {
            var hidden = await ReadAsync<T>(anonymousClient, $"{baseUrl}/entityId/{hiddenId}");
            Assert.Empty(hidden);
        }

        var published = await ReadAsync<T>(anonymousClient, $"{baseUrl}/entityId/{publishedId}");
        Assert.Equal("Published translation", translatedText(Assert.Single(published)));

        var byLanguage = await ReadAsync<T>(anonymousClient, $"{baseUrl}/languageId/{languageId}");
        Assert.DoesNotContain(byLanguage, item => entityId(item) == draftId || otherHiddenIds.Contains(entityId(item)));
        Assert.Contains(byLanguage, item => entityId(item) == publishedId);

        var adminEntityUrl = $"{baseUrl}/admin/entityId/{draftId}";
        var adminLanguageUrl = $"{baseUrl}/admin/languageId/{languageId}";
        using var unauthorizedEntity = await anonymousClient.GetAsync(adminEntityUrl);
        using var unauthorizedLanguage = await anonymousClient.GetAsync(adminLanguageUrl);
        Assert.Equal(HttpStatusCode.Unauthorized, unauthorizedEntity.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, unauthorizedLanguage.StatusCode);

        var adminDraft = await ReadAsync<T>(adminClient, adminEntityUrl);
        Assert.Equal(draftId, entityId(Assert.Single(adminDraft)));
        var adminByLanguage = await ReadAsync<T>(adminClient, adminLanguageUrl);
        Assert.Contains(adminByLanguage, item => entityId(item) == draftId);
    }

    private static async Task<T[]> ReadAsync<T>(HttpClient client, string url)
    {
        var items = await client.GetFromJsonAsync<T[]>(url);
        Assert.NotNull(items);
        return items;
    }
}

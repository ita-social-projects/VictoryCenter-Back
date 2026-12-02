using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using VictoryCenter.DAL.Enums;
using VictoryCenter.IntegrationTests.Utils;
using VictoryCenter.IntegrationTests.Utils.DbFixture;
using Entities = VictoryCenter.DAL.Entities;

namespace VictoryCenter.IntegrationTests.ControllerTests.Donate;

public class BankIdentifierValidationTests(IntegrationTestDbFixture fixture) : BaseTestClass(fixture)
{
    public static IEnumerable<object[]> MalformedIdentifiers()
    {
        foreach (var update in new[] { false, true })
        {
            yield return ["UahBankDetails", "edrpou", "1234567\n", update];
            yield return ["UahBankDetails", "ukrainianIban", "UA" + new string('1', 26) + "\n", update];
            yield return ["UahBankDetails", "ukrainianIban", "UA" + new string('\u0661', 27), update];
            yield return ["ForeignBankDetails", "swift", "ABCDEFG\n", update];
            yield return ["ForeignBankDetails", "ukrainianIban", "UA" + new string('1', 26) + "\n", update];
            yield return ["ForeignBankDetails", "ukrainianIban", "UA" + new string('\u0661', 27), update];
            yield return ["CorrespondentBankDetails", "swift", "ABCDEFG\n", update];
        }
    }

    [Theory]
    [MemberData(nameof(MalformedIdentifiers))]
    public async Task MalformedIdentifier_ReturnsBadRequestWithoutChangingPersistence(
        string route, string field, string value, bool update)
    {
        var parentId = route == "CorrespondentBankDetails" ? await CreateAsync("ForeignBankDetails", Payload("ForeignBankDetails", 0)) : 0;
        var valid = Payload(route, parentId);
        var id = update ? await CreateAsync(route, valid) : 0;
        var before = await SnapshotAsync(route);
        var invalid = Payload(route, parentId);
        invalid[field] = value;
        if (update)
        {
            invalid.Remove("currency");
            invalid.Remove("foreignBankDetailsId");
        }

        using var response = update
            ? await Fixture.HttpClient.PutAsJsonAsync($"/api/{route}/{id}", invalid)
            : await Fixture.HttpClient.PostAsJsonAsync($"/api/{route}", invalid);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains(field, await response.Content.ReadAsStringAsync(), StringComparison.OrdinalIgnoreCase);
        Assert.Equal(before, await SnapshotAsync(route));
    }

    private async Task<long> CreateAsync(string route, Dictionary<string, object?> payload)
    {
        using var response = await Fixture.HttpClient.PostAsJsonAsync($"/api/{route}", payload);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt64();
    }

    private static Dictionary<string, object?> Payload(string route, long parentId)
    {
        var result = new Dictionary<string, object?> { ["name"] = "Validation probe" };
        if (route == "CorrespondentBankDetails")
        {
            result["swift"] = "BOFAUS3N";
            result["account"] = "1234567890";
            result["foreignIban"] = null;
            result["foreignBankDetailsId"] = parentId;
        }
        else
        {
            result["receiver"] = "Receiver";
            result["ukrainianIban"] = "UA" + new string('1', 27);
            if (route == "UahBankDetails")
            {
                result["edrpou"] = "12345678";
                result["paymentPurpose"] = "Donation";
            }
            else
            {
                result["swift"] = "BOFAUS3N";
                result["address"] = "Address";
                result["currency"] = (int)BankCurrency.Usd;
            }
        }

        return result;
    }

    private async Task<string> SnapshotAsync(string route)
    {
        object rows = route switch
        {
            "UahBankDetails" => await Fixture.DbContext.Set<Entities.UahBankDetails>().AsNoTracking().OrderBy(row => row.Id)
                .Select(row => new { row.Id, row.Name, row.Receiver, row.Edrpou, row.UkrainianIban, row.PaymentPurpose }).ToListAsync(),
            "ForeignBankDetails" => await Fixture.DbContext.Set<Entities.ForeignBankDetails>().AsNoTracking().OrderBy(row => row.Id)
                .Select(row => new { row.Id, row.Name, row.Receiver, row.Swift, row.UkrainianIban, row.Address }).ToListAsync(),
            _ => await Fixture.DbContext.Set<Entities.CorrespondentBankDetails>().AsNoTracking().OrderBy(row => row.Id)
                .Select(row => new { row.Id, row.Name, row.Swift, row.Account, row.ForeignIban, row.ForeignBankDetailsId }).ToListAsync(),
        };
        return JsonSerializer.Serialize(rows);
    }
}

using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using VictoryCenter.DAL.Entities;
using VictoryCenter.IntegrationTests.Utils;
using VictoryCenter.IntegrationTests.Utils.DbFixture;

namespace VictoryCenter.IntegrationTests.ControllerTests.CompanyProfiles.Get;

public class GetPublicCompanyProfileTests : BaseTestClass
{
    private const string ApiPath = "/api/CompanyProfile";

    public GetPublicCompanyProfileTests(IntegrationTestDbFixture fixture)
        : base(fixture)
    {
    }

    public override async Task InitializeAsync()
    {
        await base.InitializeAsync();

        if (!await Fixture.DbContext.CompanyProfileContacts.AnyAsync())
        {
            var profile = new CompanyProfile();
            Fixture.DbContext.CompanyProfiles.Add(profile);

            Fixture.DbContext.CompanyProfileContacts.Add(new CompanyProfileContact
            {
                Profile = profile,
                CorrespondenceEmail = "company@victorycenter.com",
                Address = "Fake Address",
                Email = "fake@test.com",
                Motto = "Fake Motto",
                Phone = "+380501234567"
            });
            await Fixture.DbContext.SaveChangesAsync();
        }
    }

    [Fact]
    public async Task GetCompanyProfile_WhenAnonymous_ShouldReturnContactsWithoutPhone()
    {
        var expectedContact = await Fixture.DbContext.CompanyProfileContacts.AsNoTracking().FirstAsync();
        using var anonymousClient = Fixture.Factory.CreateClient();

        var response = await anonymousClient.GetAsync(ApiPath);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var contacts = document.RootElement.GetProperty("contacts");

        Assert.False(contacts.TryGetProperty("phone", out _));
        Assert.Equal(expectedContact.Email, contacts.GetProperty("email").GetString());
        Assert.Equal(expectedContact.Address, contacts.GetProperty("address").GetString());
        Assert.DoesNotContain(expectedContact.Phone, document.RootElement.GetRawText());
    }
}

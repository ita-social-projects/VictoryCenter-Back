using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using VictoryCenter.BLL.DTOs.Admin.CompanyProfiles;
using VictoryCenter.DAL.Entities;
using VictoryCenter.IntegrationTests.Utils;
using VictoryCenter.IntegrationTests.Utils.DbFixture;

namespace VictoryCenter.IntegrationTests.ControllerTests.CompanyProfiles.Get;

public class GetAdminCompanyProfileTests : BaseTestClass
{
    private const string ApiPath = "/api/CompanyProfile/admin";

    public GetAdminCompanyProfileTests(IntegrationTestDbFixture fixture)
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
    public async Task GetCompanyProfile_WhenAuthorized_ShouldReturnOkWithPhone()
    {
        var expectedContact = await Fixture.DbContext.CompanyProfileContacts.AsNoTracking().FirstAsync();

        var response = await Fixture.HttpClient.GetAsync(ApiPath);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<CompanyProfileDto>(JsonOptions);
        Assert.NotNull(result);
        Assert.Equal(expectedContact.Phone, result.Contacts.Phone);
        Assert.Equal(expectedContact.Email, result.Contacts.Email);
        Assert.Equal(expectedContact.Address, result.Contacts.Address);
    }

    [Fact]
    public async Task GetCompanyProfile_WhenAnonymous_ShouldReturnUnauthorized()
    {
        using var anonymousClient = Fixture.Factory.CreateClient();

        var response = await anonymousClient.GetAsync(ApiPath);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}

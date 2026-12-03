using AutoMapper;
using Moq;
using VictoryCenter.BLL.DTOs.Public.CompanyProfile;
using VictoryCenter.BLL.Mapping.CompanyProfile;
using VictoryCenter.BLL.Mapping.Localization.Languages;
using VictoryCenter.BLL.Queries.Public.CompanyProfile.Get;
using VictoryCenter.DAL.Entities;
using VictoryCenter.DAL.Entities.Localization;
using VictoryCenter.DAL.Repositories.Interfaces.Base;
using VictoryCenter.DAL.Repositories.Interfaces.CompanyProfile;
using VictoryCenter.DAL.Repositories.Options;

namespace VictoryCenter.UnitTests.MediatRHandlersTests.CompanyProfile;

public class GetPublicCompanyProfileHandlerTests
{
    private readonly Mock<IRepositoryWrapper> _repositoryWrapperMock = new();
    private readonly Mock<ICompanyProfileRepository> _companyProfileRepositoryMock = new();
    private readonly IMapper _mapper = new MapperConfiguration(config =>
    {
        config.AddProfile<CompanyProfileMappingProfile>();
        config.AddProfile<LocalizationsLanguageProfile>();
    }).CreateMapper();

    private readonly DAL.Entities.CompanyProfile _entity = new()
    {
        Id = 1,
        Contact = new CompanyProfileContact
        {
            Id = 10,
            Phone = "+380501234567",
            Address = "Kyiv, Str 1",
            Email = "test@test.com",
            CorrespondenceEmail = "corr@test.com",
            Motto = "Motto",
            Localizations = new List<CompanyProfileContactLocalization>
            {
                new()
                {
                    EntityId = 10,
                    LanguageId = 2,
                    Address = "Kyiv, St 1",
                    Motto = "Motto EN",
                    Language = new LocalizationLanguage { Id = 2, Code = "en", Name = "English" }
                }
            }
        },
        Requisite = new CompanyProfileRequisite
        {
            Id = 20,
            Recipient = "Recipient",
            Edrpou = "12345678",
            Address = "Requisite Address"
        },
        SocialLinks = []
    };

    public GetPublicCompanyProfileHandlerTests()
    {
        _repositoryWrapperMock
            .SetupGet(x => x.CompanyProfileRepository)
            .Returns(_companyProfileRepositoryMock.Object);
    }

    [Fact]
    public void PublicCompanyProfileContactsDto_ShouldNotExposePhone()
    {
        Assert.Null(typeof(PublicCompanyProfileContactsDto).GetProperty("Phone"));
    }

    [Fact]
    public async Task Handle_ShouldReturnProfileWithoutPhone_WhenProfileExists()
    {
        _companyProfileRepositoryMock
            .Setup(x => x.GetFirstOrDefaultAsync(It.IsAny<QueryOptions<DAL.Entities.CompanyProfile>?>()))
            .ReturnsAsync(_entity);

        var handler = new GetPublicCompanyProfileHandler(_repositoryWrapperMock.Object, _mapper);

        var result = await handler.Handle(new GetPublicCompanyProfileQuery(), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(_entity.Contact.Address, result.Value.Contacts.Address);
        Assert.Equal(_entity.Contact.Email, result.Value.Contacts.Email);
        Assert.Equal(_entity.Contact.CorrespondenceEmail, result.Value.Contacts.CorrespondenceEmail);
        Assert.Equal(_entity.Contact.Motto, result.Value.Contacts.Motto);

        var localization = Assert.Single(result.Value.Contacts.Localizations);
        Assert.Equal("en", localization.LocalizationInfoDto.Code);
        Assert.Equal("Motto EN", localization.Motto);

        Assert.Equal(_entity.Requisite.Recipient, result.Value.Requisites.Recipient);
        Assert.Empty(result.Value.SocialLinks);
    }

    [Fact]
    public async Task Handle_ShouldReturnEmptyDto_WhenProfileNotFound()
    {
        _companyProfileRepositoryMock
            .Setup(x => x.GetFirstOrDefaultAsync(It.IsAny<QueryOptions<DAL.Entities.CompanyProfile>?>()))
            .ReturnsAsync((DAL.Entities.CompanyProfile?)null);

        var handler = new GetPublicCompanyProfileHandler(_repositoryWrapperMock.Object, _mapper);

        var result = await handler.Handle(new GetPublicCompanyProfileQuery(), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(string.Empty, result.Value.Contacts.Address);
        Assert.Equal(string.Empty, result.Value.Contacts.Email);
        Assert.Equal(string.Empty, result.Value.Contacts.CorrespondenceEmail);
        Assert.Equal(string.Empty, result.Value.Contacts.Motto);
        Assert.Empty(result.Value.Contacts.Localizations);
        Assert.Equal(string.Empty, result.Value.Requisites.Recipient);
        Assert.Empty(result.Value.Requisites.Localizations);
        Assert.Empty(result.Value.SocialLinks);
    }
}

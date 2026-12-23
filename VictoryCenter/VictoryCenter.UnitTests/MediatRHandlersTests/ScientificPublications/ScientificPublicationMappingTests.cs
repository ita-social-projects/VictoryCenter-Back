using AutoMapper;
using VictoryCenter.BLL.DTOs.Admin.ScientificPublications;
using VictoryCenter.BLL.DTOs.Public.ScientificPublications;
using VictoryCenter.BLL.DTOs.Common;
using VictoryCenter.DAL.Entities.Localization;
using VictoryCenter.BLL.Mapping.Localization.ScientificPublications;
using VictoryCenter.BLL.Mapping.ScientificPublications;
using VictoryCenter.DAL.Entities;
using VictoryCenter.DAL.Enums;

namespace VictoryCenter.UnitTests.MediatRHandlersTests.ScientificPublications;

public class ScientificPublicationMappingTests
{
    private readonly IMapper _mapper = ScientificPublicationTestData.CreateMapper();

    [Fact]
    public void Configuration_IsValid()
    {
        var configuration = new MapperConfiguration(config =>
        {
            config.AddProfile<ScientificPublicationsProfile>();
            config.AddProfile<ScientificPublicationLocalizationsProfile>();
            config.CreateMap<LocalizationLanguage, LocalizationInfoDto>();
        });

        configuration.AssertConfigurationIsValid();
    }

    [Fact]
    public void CreateDto_ShouldTrimTextAndNormalizeBlankUrl()
    {
        var entity = _mapper.Map<ScientificPublication>(new CreateScientificPublicationDto
        {
            Title = "  Title ",
            Description = " Description  ",
            ExternalUrl = "   ",
            Status = Status.Published
        });

        Assert.Equal("Title", entity.Title);
        Assert.Equal("Description", entity.Description);
        Assert.Null(entity.ExternalUrl);
        Assert.Equal(Status.Published, entity.Status);
        Assert.Null(entity.PdfBlobName);
    }

    [Fact]
    public void CreateDto_ShouldTrimUrl()
    {
        var entity = _mapper.Map<ScientificPublication>(new CreateScientificPublicationDto
        {
            Title = "T",
            Description = "D",
            ExternalUrl = "  https://example.com/a  "
        });

        Assert.Equal("https://example.com/a", entity.ExternalUrl);
    }

    [Fact]
    public void UpdateDto_ShouldNotOverwriteStoredPdfFields()
    {
        var entity = ScientificPublicationTestData.Publication(pdf: "blob.pdf");

        _mapper.Map(new UpdateScientificPublicationDto { Title = "New", Description = "New", Status = Status.Published }, entity);

        Assert.Equal("blob.pdf", entity.PdfBlobName);
        Assert.Equal("stored.pdf", entity.PdfFileName);
        Assert.Equal(64, entity.PdfFileSizeBytes);
        Assert.Equal("New", entity.Title);
    }

    [Fact]
    public void AdminDto_ShouldExposeFileMetadataAndAdminUrlButNeverTheBlobName()
    {
        var dto = _mapper.Map<ScientificPublicationDto>(ScientificPublicationTestData.Publication(id: 7, pdf: "secret-blob.pdf"));

        Assert.True(dto.HasPdf);
        Assert.Equal("stored.pdf", dto.PdfFileName);
        Assert.Equal(64, dto.PdfFileSizeBytes);
        Assert.Equal("/api/ScientificPublications/admin/7/file", dto.PdfUrl);
        Assert.DoesNotContain("secret-blob", System.Text.Json.JsonSerializer.Serialize(dto), StringComparison.Ordinal);
    }

    [Fact]
    public void PublicDto_ShouldExposePublicFileUrlAndNeverTheBlobName()
    {
        var dto = _mapper.Map<PublishedScientificPublicationDto>(
            ScientificPublicationTestData.Publication(id: 7, pdf: "secret-blob.pdf"));

        Assert.True(dto.HasPdf);
        Assert.Equal("/api/ScientificPublications/7/file", dto.PdfUrl);
        Assert.DoesNotContain("secret-blob", System.Text.Json.JsonSerializer.Serialize(dto), StringComparison.Ordinal);
    }

    [Fact]
    public void Dtos_UrlOnlyPublication_ShouldHaveNoPdf()
    {
        var entity = ScientificPublicationTestData.Publication(pdf: null);

        var admin = _mapper.Map<ScientificPublicationDto>(entity);
        var published = _mapper.Map<PublishedScientificPublicationDto>(entity);

        Assert.False(admin.HasPdf);
        Assert.Null(admin.PdfUrl);
        Assert.False(published.HasPdf);
        Assert.Null(published.PdfUrl);
        Assert.Equal("https://example.com/paper", published.ExternalUrl);
    }
}

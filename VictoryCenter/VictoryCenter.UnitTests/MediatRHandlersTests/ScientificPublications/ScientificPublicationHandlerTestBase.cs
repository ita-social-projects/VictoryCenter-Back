using AutoMapper;
using Microsoft.AspNetCore.Http;
using Moq;
using VictoryCenter.BLL.DTOs.Common;
using VictoryCenter.DAL.Entities.Localization;
using VictoryCenter.BLL.Mapping.Localization.ScientificPublications;
using VictoryCenter.BLL.Mapping.ScientificPublications;
using VictoryCenter.DAL.Entities;
using VictoryCenter.DAL.Enums;

namespace VictoryCenter.UnitTests.MediatRHandlersTests.ScientificPublications;

internal static class ScientificPublicationTestData
{
    public static readonly DateTimeOffset Now = new(2026, 12, 8, 10, 0, 0, TimeSpan.Zero);

    public static IMapper CreateMapper() => new MapperConfiguration(config =>
    {
        config.AddProfile<ScientificPublicationsProfile>();
        config.AddProfile<ScientificPublicationLocalizationsProfile>();
        config.CreateMap<LocalizationLanguage, LocalizationInfoDto>();
    }).CreateMapper();

    public static Mock<TimeProvider> CreateClock()
    {
        var clock = new Mock<TimeProvider>();
        clock.Setup(c => c.GetUtcNow()).Returns(Now);
        return clock;
    }

    public static IFormFile PdfFile(string fileName = "paper.pdf", long length = 128)
    {
        var file = new Mock<IFormFile>();
        file.SetupGet(f => f.FileName).Returns(fileName);
        file.SetupGet(f => f.Length).Returns(length);
        file.SetupGet(f => f.ContentType).Returns("application/pdf");
        return file.Object;
    }

    public static ScientificPublication Publication(
        long id = 1,
        string? pdf = null,
        string? url = "https://example.com/paper",
        Status status = Status.Draft) => new()
    {
        Id = id,
        Title = "Title",
        Description = "Description",
        PdfBlobName = pdf,
        PdfFileName = pdf is null ? null : "stored.pdf",
        PdfFileSizeBytes = pdf is null ? null : 64,
        ExternalUrl = url,
        Priority = id,
        Status = status,
        CreatedAt = Now.AddDays(-1),
        UpdatedAt = Now.AddDays(-1)
    };
}

using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Moq;
using VictoryCenter.BLL.Interfaces.BlobStorage;
using VictoryCenter.BLL.Interfaces.PdfStorage;
using VictoryCenter.BLL.Services.BlobStorage;
using VictoryCenter.BLL.Services.PdfStorage;
using VictoryCenter.BLL.Services.StorageLifecycle;
using VictoryCenter.WebAPI.Extensions;

namespace VictoryCenter.UnitTests.ConfigurationTests;

public class StorageProviderConfigurationTests
{
    [Theory]
    [InlineData("Local", "/webroot", "local-images", "local-pdfs")]
    [InlineData("Azure", "/azure", "azure-images", "azure-pdfs")]
    public void AddCustomServices_BindsSelectedProviderWithoutChangingStorageRegistrations(
        string provider,
        string expectedRoot,
        string expectedImages,
        string expectedPdfs)
    {
        var services = new ServiceCollection();
        var environment = new Mock<IWebHostEnvironment>();
        environment.SetupGet(value => value.WebRootPath).Returns("/webroot");
        services.AddSingleton(environment.Object);

        services.AddCustomServices(CreateConfiguration(provider));

        using var serviceProvider = services.BuildServiceProvider();
        var images = serviceProvider.GetRequiredService<IOptions<BlobEnvironmentVariables>>().Value;
        var pdfs = serviceProvider.GetRequiredService<IOptions<PdfEnvironmentVariables>>().Value;

        Assert.Equal(expectedRoot, images.RootPath);
        Assert.Equal(expectedRoot, pdfs.RootPath);
        Assert.Equal(expectedImages, images.ImagesSubPath);
        Assert.Equal(expectedPdfs, pdfs.PdfSubPath);
        Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(IBlobService)
            && descriptor.ImplementationType == typeof(ImageStorageService)
            && descriptor.Lifetime == ServiceLifetime.Scoped);
        Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(IPdfService)
            && descriptor.ImplementationType == typeof(PdfStorageService)
            && descriptor.Lifetime == ServiceLifetime.Scoped);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("local")]
    [InlineData("Unsupported")]
    public void AddCustomServices_UnsupportedProvider_PreservesConfigurationError(string? provider)
    {
        var services = new ServiceCollection();

        var error = Assert.Throws<InvalidOperationException>(
            () => services.AddCustomServices(CreateConfiguration(provider)));

        Assert.Equal($"Unsupported Blob Service Type: {provider}", error.Message);
    }

    private static IConfiguration CreateConfiguration(string? provider)
    {
        return new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["BlobEnvironmentVariables:ServiceType"] = provider,
            ["BlobEnvironmentVariables:Local:RootPath"] = "/configured-local",
            ["BlobEnvironmentVariables:Local:ImagesSubPath"] = "local-images",
            ["BlobEnvironmentVariables:Local:PdfSubPath"] = "local-pdfs",
            ["BlobEnvironmentVariables:Azure:RootPath"] = "/azure",
            ["BlobEnvironmentVariables:Azure:ImagesSubPath"] = "azure-images",
            ["BlobEnvironmentVariables:Azure:PdfSubPath"] = "azure-pdfs",
            ["EmailOptions:EmailProvider"] = "Dummy",
        }).Build();
    }
}

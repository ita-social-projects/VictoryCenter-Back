using VictoryCenter.DAL.Data.EntityTypeConfigurations;

namespace VictoryCenter.BLL.Constants;

public static class ScientificPublicationConstants
{
    public static readonly int TitleMinLength = 1;
    public static readonly int TitleMaxLength = ScientificPublicationConfig.TitleMaxLength;
    public static readonly int DescriptionMinLength = 1;
    public static readonly int DescriptionMaxLength = ScientificPublicationConfig.DescriptionMaxLength;
    public static readonly int ExternalUrlMaxLength = ScientificPublicationConfig.ExternalUrlMaxLength;
    public static readonly int PdfFileNameMaxLength = 255;
    public static readonly int PdfFileExtensionMaxLength = 16;

    public static readonly string PdfFileRouteTemplate = "/api/ScientificPublications/{0}/file";
    public static readonly string AdminPdfFileRouteTemplate = "/api/ScientificPublications/admin/{0}/file";

    public static readonly string ExternalUrlMustBeHttpOrHttps =
        "ExternalUrl must be an absolute http or https URL without embedded credentials";

    public static readonly string ResourceRequired =
        "A scientific publication must provide at least one resource: a PDF file or an external URL";

    public static readonly string CannotRemovePdfAndUploadFile =
        "A new PDF file cannot be uploaded while RemovePdf is set";

    public static readonly string LocalizationAlreadyExists =
        "A translation for this scientific publication and language already exists";

    public static readonly string LocalizationForPrimaryLanguageNotAllowed =
        "Translations cannot be created for the primary language; its content is stored on the scientific publication";

    public static bool IsSafeExternalUrl(string? url) => MediaCoverageItemConstants.IsSafeExternalUrl(url);
}

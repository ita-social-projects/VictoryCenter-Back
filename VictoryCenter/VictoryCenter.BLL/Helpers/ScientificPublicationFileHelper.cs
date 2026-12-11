using VictoryCenter.BLL.Constants;

namespace VictoryCenter.BLL.Helpers;

public static class ScientificPublicationFileHelper
{
    public static string GetDisplayFileName(string? clientFileName)
    {
        var normalizedFileName = clientFileName?.Replace('\\', '/');
        var name = new string((Path.GetFileName(normalizedFileName) ?? string.Empty).Where(c => !char.IsControl(c)).ToArray()).Trim();
        var maxLength = ScientificPublicationConstants.PdfFileNameMaxLength;
        if (name.Length > maxLength)
        {
            var extension = Path.GetExtension(name);
            if (extension.Length > ScientificPublicationConstants.PdfFileExtensionMaxLength)
            {
                // Overlong "extension" is not a real extension: plain truncation.
                name = name[..maxLength];
            }
            else
            {
                var stem = Path.GetFileNameWithoutExtension(name);
                var stemLength = maxLength - extension.Length;
                name = string.Concat(stem.AsSpan(0, stemLength), extension);
            }
        }

        return string.IsNullOrWhiteSpace(name) ? "document.pdf" : name;
    }
}

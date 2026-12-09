namespace VictoryCenter.BLL.Interfaces.HtmlSanitization;

public interface ISafeLinkUrlValidator
{
    /// <summary>
    /// Checks whether a URL may be used as the href of a rich-text link.
    /// </summary>
    /// <param name="url">The decoded href value.</param>
    /// <returns><c>true</c> when the link can be kept; otherwise <c>false</c>, and the link is unwrapped.</returns>
    bool IsSafe(string? url);
}

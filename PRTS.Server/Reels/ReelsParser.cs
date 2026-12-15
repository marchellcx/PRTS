using System.Text.RegularExpressions;

namespace PRTS.Reels;

/// <summary>
/// Provides methods for extracting Instagram Reel shortcodes and creating canonical Reel URLs.
/// </summary>
public static class ReelsParser
{
    /// <summary>
    /// Provides a regular expression that matches Reel or post URLs and captures their shortcode.
    /// </summary>
    /// <remarks>The expression ignores case and is compiled for reuse.</remarks>
    public static Regex ShortcodeRegex = new(@"/(?:reel|reels|p)/(?<shortcode>[A-Za-z0-9_-]+)", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    /// <summary>
    /// Extracts the shortcode from a URL or HTML string.
    /// </summary>
    /// <param name="urlOrHtml">The URL or HTML string containing the shortcode.</param>
    /// <returns>The extracted shortcode, or null if the input is empty or no shortcode is found.</returns>
    public static string? ExtractShortcode(string? urlOrHtml)
    {
        if (string.IsNullOrWhiteSpace(urlOrHtml))
        {
            Utils.Debug("ReelsParser", "Empty input");
            return null;
        }

        var m = ShortcodeRegex.Match(urlOrHtml);

        Utils.Debug("ReelsParser", $"Match: Success={m.Success} Groups={string.Join(",", m.Groups.Keys.Select(k => $"{k}={m.Groups[k].Value}"))}");
        return m.Success ? m.Groups["shortcode"].Value : null;
    }

    /// <summary>
    /// Converts an Instagram reel URL or HTML containing a reel link to a canonical reel URL.
    /// </summary>
    /// <remarks>The returned URL uses the <c>https://www.instagram.com/reel/{shortcode}/</c>
    /// format.</remarks>
    /// <param name="urlOrHtml">The Instagram reel URL or HTML text from which to extract the reel shortcode.</param>
    /// <returns>The canonical Instagram reel URL, or <see langword="null" /> when no reel shortcode is found.</returns>
    public static string? ToCanonicalReelUrl(string? urlOrHtml)
    {
        var code = ExtractShortcode(urlOrHtml);
        return code is null ? null : $"https://www.instagram.com/reel/{code}/";
    }
}

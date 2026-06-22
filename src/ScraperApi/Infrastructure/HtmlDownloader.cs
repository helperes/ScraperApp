using System.Globalization;
using System.Text;
using ScraperApi.Application;

namespace ScraperApi.Infrastructure;

/// <summary>
/// Downloads location listings from solicitors.com.
/// The site serves a server-rendered page per location at the templated URL
/// <c>https://www.solicitors.com/{slug}-solicitors.html</c>. Only a User-Agent
/// header is required (configured on the typed HttpClient); no cookies needed.
/// </summary>
public sealed class HtmlDownloader : IHtmlDownloader
{
    private readonly HttpClient _httpClient;

    public HtmlDownloader(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<string> DownloadLocationAsync(string location, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(location))
        {
            throw new ArgumentException("Location must be provided.", nameof(location));
        }

        var slug = ToSlug(location);
        var relativeUrl = $"{slug}-solicitors.html";

        using var response = await _httpClient.GetAsync(relativeUrl, cancellationToken);
        response.EnsureSuccessStatusCode();

        return await response.Content.ReadAsStringAsync(cancellationToken);
    }

    /// <summary>
    /// Converts a location to the site's URL slug: lower-cased, accents removed,
    /// runs of non-alphanumeric characters collapsed to single hyphens.
    /// e.g. "Newcastle upon Tyne" -> "newcastle-upon-tyne".
    /// </summary>
    internal static string ToSlug(string location)
    {
        var normalized = location.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(normalized.Length);
        var lastWasHyphen = false;

        foreach (var ch in normalized)
        {
            var category = CharUnicodeInfo.GetUnicodeCategory(ch);
            if (category == UnicodeCategory.NonSpacingMark)
            {
                continue; // strip accent marks
            }

            if (char.IsLetterOrDigit(ch))
            {
                builder.Append(ch);
                lastWasHyphen = false;
            }
            else if (!lastWasHyphen && builder.Length > 0)
            {
                builder.Append('-');
                lastWasHyphen = true;
            }
        }

        return builder.ToString().Trim('-');
    }
}

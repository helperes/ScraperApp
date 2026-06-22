namespace ScraperApi.Application;

/// <summary>
/// Fetches raw HTML for a location listing. Isolating the network behind this
/// interface keeps <see cref="ISolicitorParser"/> free of I/O so it can be
/// unit-tested against saved HTML, and lets us target other listing sites by
/// swapping the implementation.
/// </summary>
public interface IHtmlDownloader
{
    /// <summary>
    /// Downloads the HTML for the given location slug page.
    /// </summary>
    /// <param name="location">Human-readable location, e.g. "London".</param>
    /// <returns>Raw HTML document text.</returns>
    Task<string> DownloadLocationAsync(string location, CancellationToken cancellationToken = default);
}

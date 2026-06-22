using ScraperApi.Domain;

namespace ScraperApi.Application;

/// <summary>
/// Parses a location listing's raw HTML into <see cref="Solicitor"/> objects.
/// Kept free of any network I/O so it can be unit-tested against saved HTML.
/// </summary>
public interface ISolicitorParser
{
    /// <summary>
    /// Extracts all solicitors from a location listing page.
    /// </summary>
    /// <param name="html">Raw HTML of the listing page.</param>
    /// <param name="location">Location label to stamp on each result.</param>
    IReadOnlyList<Solicitor> Parse(string html, string location);
}

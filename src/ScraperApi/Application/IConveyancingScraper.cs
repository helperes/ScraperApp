using ScraperApi.Domain;

namespace ScraperApi.Application;

/// <summary>
/// Orchestrates scraping across a set of locations: for each location it
/// downloads the listing and parses it into solicitors, isolating per-location
/// failures so a single bad location does not abort the whole search.
/// </summary>
public interface IConveyancingScraper
{
    Task<IReadOnlyList<LocationSearchResult>> ScrapeAsync(
        IEnumerable<string> locations,
        CancellationToken cancellationToken = default);
}

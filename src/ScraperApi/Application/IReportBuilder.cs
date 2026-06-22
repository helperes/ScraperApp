using ScraperApi.Domain;

namespace ScraperApi.Application;

/// <summary>
/// Turns raw scrape results into an insight report: headline totals,
/// per-location market breakdown, and a national leaderboard.
/// </summary>
public interface IReportBuilder
{
    SolicitorReport Build(IReadOnlyList<LocationSearchResult> results);
}

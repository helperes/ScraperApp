using ScraperApi.Domain;

namespace ScraperApi.Application;

/// <summary>
/// Default <see cref="ISearchSolicitorsService"/>. Composes the scraper, the
/// history store and the report builder into the single search workflow,
/// isolating that orchestration from any transport (HTTP/CLI/job).
/// </summary>
public sealed class SearchSolicitorsService : ISearchSolicitorsService
{
    private readonly IConveyancingScraper _scraper;
    private readonly IReportBuilder _reportBuilder;
    private readonly ISearchHistoryStore _history;

    public SearchSolicitorsService(
        IConveyancingScraper scraper,
        IReportBuilder reportBuilder,
        ISearchHistoryStore history)
    {
        _scraper = scraper;
        _reportBuilder = reportBuilder;
        _history = history;
    }

    public async Task<SearchSolicitorsResult> SearchAsync(
        IReadOnlyList<string> locations,
        CancellationToken cancellationToken = default)
    {
        var targets = (locations is { Count: > 0 })
            ? locations
            : DefaultLocations.All.ToList();

        var results = await _scraper.ScrapeAsync(targets, cancellationToken);

        // Capture when the previous run happened (if any) BEFORE saving this one,
        // and detect new firms against that prior snapshot.
        var lastSearchAt = await _history.GetLastSearchTimeAsync(cancellationToken);
        var newSolicitors = await _history.DetectNewSolicitorsAsync(results, cancellationToken);
        await _history.SaveSnapshotAsync(results, cancellationToken);

        var report = _reportBuilder.Build(results);

        return new SearchSolicitorsResult
        {
            Report = report,
            NewSolicitors = newSolicitors,
            LastSearchAt = lastSearchAt,
        };
    }
}

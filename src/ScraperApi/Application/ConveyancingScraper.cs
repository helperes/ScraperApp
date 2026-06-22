using System.Diagnostics;
using Microsoft.Extensions.Logging;
using ScraperApi.Domain;

namespace ScraperApi.Application;

/// <summary>
/// Default orchestrator. Composes <see cref="IHtmlDownloader"/> and
/// <see cref="ISolicitorParser"/>, scraping each requested location
/// concurrently and capturing per-location success/failure and timing.
/// </summary>
public sealed class ConveyancingScraper : IConveyancingScraper
{
    private readonly IHtmlDownloader _downloader;
    private readonly ISolicitorParser _parser;
    private readonly ILogger<ConveyancingScraper> _logger;

    public ConveyancingScraper(
        IHtmlDownloader downloader,
        ISolicitorParser parser,
        ILogger<ConveyancingScraper> logger)
    {
        _downloader = downloader;
        _parser = parser;
        _logger = logger;
    }

    public async Task<IReadOnlyList<LocationSearchResult>> ScrapeAsync(
        IEnumerable<string> locations,
        CancellationToken cancellationToken = default)
    {
        // De-duplicate and normalise while preserving the caller's order.
        var distinct = locations
            .Where(l => !string.IsNullOrWhiteSpace(l))
            .Select(l => l.Trim())
            .DistinctBy(l => l.ToLowerInvariant())
            .ToList();

        var tasks = distinct.Select(location => ScrapeLocationAsync(location, cancellationToken));
        return await Task.WhenAll(tasks);
    }

    private async Task<LocationSearchResult> ScrapeLocationAsync(string location, CancellationToken cancellationToken)
    {
        var stopwatch = Stopwatch.StartNew();
        try
        {
            var html = await _downloader.DownloadLocationAsync(location, cancellationToken);
            var solicitors = _parser.Parse(html, location);
            stopwatch.Stop();

            _logger.LogInformation(
                "Scraped {Count} solicitors for {Location} in {Elapsed}ms",
                solicitors.Count, location, stopwatch.ElapsedMilliseconds);

            return LocationSearchResult.Ok(location, solicitors, stopwatch.Elapsed);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            stopwatch.Stop();
            _logger.LogWarning(ex, "Failed to scrape {Location}", location);
            return LocationSearchResult.Fail(location, ex.Message, stopwatch.Elapsed);
        }
    }
}

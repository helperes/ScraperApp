using Microsoft.Extensions.Logging.Abstractions;
using ScraperApi.Application;
using ScraperApi.Domain;
using Xunit;

namespace ScraperApi.Tests;

/// <summary>
/// Tests for <see cref="ConveyancingScraper"/>, the orchestrator that composes
/// the downloader and parser. Uses hand-written fakes (no mocking library) to
/// prove input normalisation and — most importantly — that a single failing
/// location is isolated into a failed result rather than aborting the search.
/// </summary>
public sealed class ConveyancingScraperTests
{
    /// <summary>Downloader whose behaviour per location is supplied by a delegate.</summary>
    private sealed class FakeDownloader(Func<string, string> handler) : IHtmlDownloader
    {
        public List<string> Requested { get; } = [];

        public Task<string> DownloadLocationAsync(string location, CancellationToken cancellationToken = default)
        {
            Requested.Add(location);
            return Task.FromResult(handler(location));
        }
    }

    /// <summary>Parser that emits one firm named after the HTML it was handed.</summary>
    private sealed class FakeParser : ISolicitorParser
    {
        public IReadOnlyList<Solicitor> Parse(string html, string location) =>
            [new Solicitor { Name = html, Location = location }];
    }

    private static ConveyancingScraper Build(IHtmlDownloader downloader, ISolicitorParser? parser = null) =>
        new(downloader, parser ?? new FakeParser(), NullLogger<ConveyancingScraper>.Instance);

    [Fact]
    public async Task ScrapeAsync_returns_one_result_per_location_preserving_order()
    {
        var downloader = new FakeDownloader(location => $"html:{location}");
        var scraper = Build(downloader);

        var results = await scraper.ScrapeAsync(["London", "Leeds", "Bristol"]);

        Assert.Equal(
            new[] { "London", "Leeds", "Bristol" },
            results.Select(r => r.Location).ToArray());
        Assert.All(results, r => Assert.True(r.Success));
    }

    [Fact]
    public async Task ScrapeAsync_deduplicates_locations_case_insensitively()
    {
        var downloader = new FakeDownloader(location => $"html:{location}");
        var scraper = Build(downloader);

        var results = await scraper.ScrapeAsync(["London", "london", "LONDON"]);

        Assert.Single(results);
        Assert.Single(downloader.Requested); // only one network call was made
    }

    [Fact]
    public async Task ScrapeAsync_ignores_blank_and_whitespace_locations()
    {
        var downloader = new FakeDownloader(location => $"html:{location}");
        var scraper = Build(downloader);

        var results = await scraper.ScrapeAsync(["London", "", "   ", null!]);

        Assert.Single(results);
        Assert.Equal("London", results[0].Location);
    }

    [Fact]
    public async Task ScrapeAsync_trims_surrounding_whitespace_from_locations()
    {
        var downloader = new FakeDownloader(location => $"html:{location}");
        var scraper = Build(downloader);

        var results = await scraper.ScrapeAsync(["  Manchester  "]);

        Assert.Equal("Manchester", Assert.Single(results).Location);
    }

    [Fact]
    public async Task ScrapeAsync_isolates_a_failing_location_without_aborting_the_others()
    {
        // Leeds throws; London and Bristol must still succeed.
        var downloader = new FakeDownloader(location =>
            location == "Leeds"
                ? throw new InvalidOperationException("boom")
                : $"html:{location}");
        var scraper = Build(downloader);

        var results = await scraper.ScrapeAsync(["London", "Leeds", "Bristol"]);

        var leeds = Assert.Single(results, r => r.Location == "Leeds");
        Assert.False(leeds.Success);
        Assert.Equal("boom", leeds.Error);
        Assert.Empty(leeds.Solicitors);

        Assert.All(
            results.Where(r => r.Location != "Leeds"),
            r => Assert.True(r.Success));
    }

    [Fact]
    public async Task ScrapeAsync_passes_downloaded_html_through_to_the_parser()
    {
        var downloader = new FakeDownloader(location => $"html:{location}");
        var scraper = Build(downloader);

        var result = Assert.Single(await scraper.ScrapeAsync(["London"]));

        // FakeParser names the firm after the HTML it received.
        var firm = Assert.Single(result.Solicitors);
        Assert.Equal("html:London", firm.Name);
    }
}

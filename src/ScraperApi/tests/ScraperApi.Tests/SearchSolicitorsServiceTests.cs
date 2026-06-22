using ScraperApi.Application;
using ScraperApi.Domain;
using Xunit;

namespace ScraperApi.Tests;

/// <summary>
/// Tests for <see cref="SearchSolicitorsService"/>, the use case that composes
/// the scraper, history store and report builder. Hand-written fakes (no mocking
/// library) prove the orchestration contract: the default-location fallback, the
/// pass-through of caller locations, the critical "read last-run time before
/// saving this run" ordering, and that the collaborators' outputs are composed
/// into the result.
/// </summary>
public sealed class SearchSolicitorsServiceTests
{
    /// <summary>Scraper that records the locations it was asked to scrape.</summary>
    private sealed class FakeScraper : IConveyancingScraper
    {
        public List<string> Requested { get; } = [];

        public Task<IReadOnlyList<LocationSearchResult>> ScrapeAsync(
            IEnumerable<string> locations,
            CancellationToken cancellationToken = default)
        {
            Requested.AddRange(locations);
            IReadOnlyList<LocationSearchResult> results =
                Requested.Select(l => LocationSearchResult.Ok(l, [], TimeSpan.Zero)).ToList();
            return Task.FromResult(results);
        }
    }

    /// <summary>History store that logs the call order and returns canned data.</summary>
    private sealed class FakeHistoryStore : ISearchHistoryStore
    {
        public List<string> Calls { get; } = [];
        public DateTimeOffset? LastSearch { get; init; }
        public IReadOnlyList<NewSolicitorAlert> Alerts { get; init; } = [];

        public Task<IReadOnlyList<NewSolicitorAlert>> DetectNewSolicitorsAsync(
            IReadOnlyList<LocationSearchResult> results,
            CancellationToken cancellationToken = default)
        {
            Calls.Add(nameof(DetectNewSolicitorsAsync));
            return Task.FromResult(Alerts);
        }

        public Task<DateTimeOffset?> GetLastSearchTimeAsync(
            CancellationToken cancellationToken = default)
        {
            Calls.Add(nameof(GetLastSearchTimeAsync));
            return Task.FromResult(LastSearch);
        }

        public Task SaveSnapshotAsync(
            IReadOnlyList<LocationSearchResult> results,
            CancellationToken cancellationToken = default)
        {
            Calls.Add(nameof(SaveSnapshotAsync));
            return Task.CompletedTask;
        }
    }

    /// <summary>Report builder that returns a fixed, identifiable report.</summary>
    private sealed class FakeReportBuilder : IReportBuilder
    {
        public SolicitorReport Report { get; } = new()
        {
            GeneratedAt = DateTimeOffset.UnixEpoch,
            Locations = [],
            TotalSolicitors = 0,
            TotalLocations = 0,
            LocationInsights = [],
            NationalRanking = [],
        };

        public SolicitorReport Build(IReadOnlyList<LocationSearchResult> results) => Report;
    }

    private static SearchSolicitorsService Build(
        FakeScraper scraper,
        FakeHistoryStore history,
        FakeReportBuilder? reportBuilder = null) =>
        new(scraper, reportBuilder ?? new FakeReportBuilder(), history);

    [Fact]
    public async Task SearchAsync_uses_default_locations_when_none_supplied()
    {
        var scraper = new FakeScraper();
        var service = Build(scraper, new FakeHistoryStore());

        await service.SearchAsync([]);

        Assert.Equal(DefaultLocations.All, scraper.Requested);
    }

    [Fact]
    public async Task SearchAsync_passes_supplied_locations_through_unchanged()
    {
        var scraper = new FakeScraper();
        var service = Build(scraper, new FakeHistoryStore());

        await service.SearchAsync(["Nottingham", "Derby"]);

        Assert.Equal(new[] { "Nottingham", "Derby" }, scraper.Requested);
    }

    [Fact]
    public async Task SearchAsync_reads_last_search_time_before_saving_the_new_snapshot()
    {
        var history = new FakeHistoryStore();
        var service = Build(new FakeScraper(), history);

        await service.SearchAsync(["London"]);

        // The last-run time must be captured before this run overwrites it,
        // otherwise the "new since last search" comparison is always empty.
        var getIndex = history.Calls.IndexOf(nameof(FakeHistoryStore.GetLastSearchTimeAsync));
        var saveIndex = history.Calls.IndexOf(nameof(FakeHistoryStore.SaveSnapshotAsync));
        Assert.True(getIndex >= 0 && getIndex < saveIndex);
    }

    [Fact]
    public async Task SearchAsync_composes_report_alerts_and_last_search_into_the_result()
    {
        var lastSearch = DateTimeOffset.UtcNow.AddDays(-1);
        var alerts = new[]
        {
            new NewSolicitorAlert { Location = "London", Name = "Alpha Legal" },
        };
        var reportBuilder = new FakeReportBuilder();
        var history = new FakeHistoryStore { LastSearch = lastSearch, Alerts = alerts };
        var service = Build(new FakeScraper(), history, reportBuilder);

        var result = await service.SearchAsync(["London"]);

        Assert.Same(reportBuilder.Report, result.Report);
        Assert.Equal(alerts, result.NewSolicitors);
        Assert.Equal(lastSearch, result.LastSearchAt);
    }
}

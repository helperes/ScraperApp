using Microsoft.EntityFrameworkCore;
using ScraperApi.Domain;
using ScraperApi.Infrastructure.Persistence;
using Xunit;

namespace ScraperApi.Tests;

/// <summary>
/// Deterministic tests for the new-solicitor alerting bonus. These prove the
/// behaviour that cannot be demonstrated reliably against the live site (which
/// returns the same firms between runs): an alert fires only when a previously
/// seen location gains a firm it did not have before.
/// </summary>
public sealed class EfSearchHistoryStoreTests
{
    private static HistoryDbContext NewContext() =>
        new(new DbContextOptionsBuilder<HistoryDbContext>()
            .UseInMemoryDatabase($"history-{Guid.NewGuid()}")
            .Options);

    private static Solicitor Firm(string name, string location = "London") =>
        new() { Name = name, Location = location };

    private static IReadOnlyList<LocationSearchResult> Run(
        string location,
        params string[] firmNames)
    {
        var firms = firmNames.Select(n => Firm(n, location)).ToList();
        return [LocationSearchResult.Ok(location, firms, TimeSpan.Zero)];
    }

    [Fact]
    public async Task First_ever_run_for_a_location_flags_all_firms_as_new()
    {
        await using var db = NewContext();
        var store = new EfSearchHistoryStore(db);

        // No prior snapshot exists for this location, so every firm found in a
        // brand-new location is treated as new.
        var alerts = await store.DetectNewSolicitorsAsync(Run("London", "Alpha", "Beta"));

        Assert.Equal(2, alerts.Count);
        Assert.Contains(alerts, a => a.Name == "Alpha" && a.Location == "London");
        Assert.Contains(alerts, a => a.Name == "Beta" && a.Location == "London");
    }

    [Fact]
    public async Task Identical_rerun_yields_no_alerts()
    {
        await using var db = NewContext();
        var store = new EfSearchHistoryStore(db);

        // First run is recorded as the baseline snapshot.
        await store.SaveSnapshotAsync(Run("London", "Alpha", "Beta"));

        // Re-running with the exact same firms must produce no alerts — this is
        // why searching the live site twice returns zero new solicitors.
        var alerts = await store.DetectNewSolicitorsAsync(Run("London", "Alpha", "Beta"));

        Assert.Empty(alerts);
    }

    [Fact]
    public async Task A_firm_absent_from_the_previous_run_raises_one_alert()
    {
        await using var db = NewContext();
        var store = new EfSearchHistoryStore(db);

        // Baseline run had two firms.
        await store.SaveSnapshotAsync(Run("London", "Alpha", "Beta"));

        // The next run adds "Gamma" — it should be flagged as new.
        var alerts = await store.DetectNewSolicitorsAsync(
            Run("London", "Alpha", "Beta", "Gamma"));

        var alert = Assert.Single(alerts);
        Assert.Equal("Gamma", alert.Name);
        Assert.Equal("London", alert.Location);
    }

    [Fact]
    public async Task Matching_is_case_insensitive_so_renamed_casing_is_not_new()
    {
        await using var db = NewContext();
        var store = new EfSearchHistoryStore(db);

        await store.SaveSnapshotAsync(Run("London", "Alpha", "Beta"));

        // Same firms, different casing — the lower-cased name key must match,
        // so no spurious alerts are raised.
        var alerts = await store.DetectNewSolicitorsAsync(Run("London", "ALPHA", "beta"));

        Assert.Empty(alerts);
    }

    [Fact]
    public async Task A_brand_new_location_flags_its_firms_while_unchanged_location_does_not()
    {
        await using var db = NewContext();
        var store = new EfSearchHistoryStore(db);

        // Baseline: only London has been searched before.
        await store.SaveSnapshotAsync(Run("London", "Alpha", "Beta"));

        // Next search re-runs the unchanged London plus a never-seen Leeds.
        IReadOnlyList<LocationSearchResult> results =
        [
            LocationSearchResult.Ok(
                "London",
                [Firm("Alpha", "London"), Firm("Beta", "London")],
                TimeSpan.Zero),
            LocationSearchResult.Ok(
                "Leeds",
                [Firm("Gamma", "Leeds"), Firm("Delta", "Leeds")],
                TimeSpan.Zero),
        ];

        var alerts = await store.DetectNewSolicitorsAsync(results);

        // London is unchanged → no alerts; Leeds is brand new → both firms flagged.
        Assert.Equal(2, alerts.Count);
        Assert.All(alerts, a => Assert.Equal("Leeds", a.Location));
        Assert.Contains(alerts, a => a.Name == "Gamma");
        Assert.Contains(alerts, a => a.Name == "Delta");
    }

    [Fact]
    public async Task New_solicitor_alerts_are_ordered_by_rating_descending()
    {
        await using var db = NewContext();
        var store = new EfSearchHistoryStore(db);

        // A brand-new location with firms of mixed (and missing) ratings.
        IReadOnlyList<LocationSearchResult> results =
        [
            LocationSearchResult.Ok(
                "London",
                [
                    new Solicitor { Name = "MidRated", Location = "London", Rating = 4.0 },
                    new Solicitor { Name = "TopRated", Location = "London", Rating = 4.9 },
                    new Solicitor { Name = "Unrated", Location = "London", Rating = null },
                    new Solicitor { Name = "LowRated", Location = "London", Rating = 3.2 },
                ],
                TimeSpan.Zero),
        ];

        var alerts = await store.DetectNewSolicitorsAsync(results);

        // Highest rating first; the unrated firm sinks to the bottom.
        Assert.Equal(
            new[] { "TopRated", "MidRated", "LowRated", "Unrated" },
            alerts.Select(a => a.Name).ToArray());
    }
}

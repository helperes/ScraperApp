using ScraperApi.Application;
using ScraperApi.Domain;
using Xunit;

namespace ScraperApi.Tests;

/// <summary>
/// Tests for <see cref="ReportBuilder"/> — the layer that turns raw scrape
/// results into insight. The most important behaviour is the Bayesian-weighted
/// national ranking, which must stop a 5-star firm with a couple of reviews from
/// leapfrogging a 4.5-star firm with thousands.
/// </summary>
public sealed class ReportBuilderTests
{
    private static readonly ReportBuilder Builder = new();

    private static Solicitor Firm(
        string name,
        double? rating = null,
        int? reviewCount = null,
        string location = "London",
        IReadOnlyList<string>? marks = null) =>
        new()
        {
            Name = name,
            Location = location,
            Rating = rating,
            ReviewCount = reviewCount,
            QualityMarks = marks ?? [],
        };

    private static LocationSearchResult Ok(string location, params Solicitor[] firms) =>
        LocationSearchResult.Ok(location, firms, TimeSpan.Zero);

    [Fact]
    public void National_ranking_weights_volume_so_a_busy_four_point_five_beats_a_sparse_five_star()
    {
        // Global mean is dragged down by the budget firm, so the sparse 5-star
        // upstart is pulled below the well-reviewed 4.5-star established firm.
        var report = Builder.Build(
        [
            Ok("London",
                Firm("Established Firm", rating: 4.5, reviewCount: 2000),
                Firm("Upstart Firm", rating: 5.0, reviewCount: 2),
                Firm("Budget Firm", rating: 3.0, reviewCount: 500)),
        ]);

        Assert.Collection(
            report.NationalRanking,
            first =>
            {
                Assert.Equal("Established Firm", first.Name);
                Assert.Equal(1, first.Rank);
            },
            second =>
            {
                Assert.Equal("Upstart Firm", second.Name);
                Assert.Equal(2, second.Rank);
            },
            third =>
            {
                Assert.Equal("Budget Firm", third.Name);
                Assert.Equal(3, third.Rank);
            });

        // Scores strictly descend in rank order.
        Assert.True(report.NationalRanking[0].Score > report.NationalRanking[1].Score);
        Assert.True(report.NationalRanking[1].Score > report.NationalRanking[2].Score);
    }

    [Fact]
    public void Unrated_firms_score_zero_and_rank_below_rated_firms()
    {
        var report = Builder.Build(
        [
            Ok("London",
                Firm("Rated Firm", rating: 4.0, reviewCount: 10),
                Firm("Unrated Firm")),
        ]);

        var unrated = Assert.Single(report.NationalRanking, r => r.Name == "Unrated Firm");
        Assert.Equal(0d, unrated.Score);
        Assert.Equal(2, unrated.Rank);
    }

    [Fact]
    public void Totals_and_overall_average_span_all_successful_locations()
    {
        var report = Builder.Build(
        [
            Ok("London",
                Firm("A", rating: 4.0, reviewCount: 10),
                Firm("B", rating: 5.0, reviewCount: 10)),
            Ok("Leeds",
                Firm("C", rating: 3.0, reviewCount: 10, location: "Leeds")),
        ]);

        Assert.Equal(3, report.TotalSolicitors);
        Assert.Equal(2, report.TotalLocations);
        Assert.Equal(4.0, report.OverallAverageRating); // (4 + 5 + 3) / 3
        Assert.Equal(new[] { "London", "Leeds" }, report.Locations);
    }

    [Fact]
    public void Location_insight_reports_density_average_accreditation_and_top_firm()
    {
        var report = Builder.Build(
        [
            Ok("London",
                Firm("Top Firm", rating: 4.8, reviewCount: 900, marks: ["Lexcel"]),
                Firm("No Marks Firm", rating: 4.0, reviewCount: 100)),
        ]);

        var insight = Assert.Single(report.LocationInsights);
        Assert.Equal("London", insight.Location);
        Assert.Equal(2, insight.SolicitorCount);
        Assert.Equal(4.4, insight.AverageRating);       // (4.8 + 4.0) / 2
        Assert.Equal(1, insight.AccreditedCount);       // only "Top Firm" has a mark
        Assert.Equal(50.0, insight.AccreditedPercentage);
        Assert.Equal("Top Firm", insight.TopFirm);      // highest-scoring in London
    }

    [Fact]
    public void Failed_locations_are_listed_with_their_error_messages()
    {
        var report = Builder.Build(
        [
            Ok("London", Firm("A", rating: 4.0, reviewCount: 10)),
            LocationSearchResult.Fail("Leeds", "timeout", TimeSpan.Zero),
        ]);

        Assert.Equal(1, report.TotalLocations); // only successful locations count
        var failure = Assert.Single(report.FailedLocations);
        Assert.Equal("Leeds: timeout", failure);
    }

    [Fact]
    public void Empty_results_produce_a_valid_but_empty_report()
    {
        var report = Builder.Build([]);

        Assert.Equal(0, report.TotalSolicitors);
        Assert.Equal(0, report.TotalLocations);
        Assert.Null(report.OverallAverageRating);
        Assert.Empty(report.NationalRanking);
        Assert.Empty(report.LocationInsights);
        Assert.Empty(report.FailedLocations);
    }
}

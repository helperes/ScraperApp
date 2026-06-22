namespace ScraperApi.Domain;

/// <summary>
/// A solicitor positioned in the national ranking, with the computed score
/// used to order them. Score blends rating and review volume so a 5-star firm
/// with 1500 reviews outranks a 5-star firm with 2 reviews.
/// </summary>
public sealed class RankedSolicitor
{
    public required int Rank { get; init; }
    public required string Name { get; init; }
    public required string Location { get; init; }
    public double? Rating { get; init; }
    public int? ReviewCount { get; init; }

    /// <summary>Computed ranking score (rating weighted by review confidence).</summary>
    public required double Score { get; init; }

    public string? Phone { get; init; }
    public string? Website { get; init; }
    public string? ProfileUrl { get; init; }
}

/// <summary>
/// Aggregated market insight for one location.
/// </summary>
public sealed class LocationInsight
{
    public required string Location { get; init; }

    /// <summary>Total firms found (market density).</summary>
    public required int SolicitorCount { get; init; }

    /// <summary>Average star rating across rated firms (null if none rated).</summary>
    public double? AverageRating { get; init; }

    /// <summary>Firms that publish at least one quality mark.</summary>
    public required int AccreditedCount { get; init; }

    /// <summary>Percentage of firms that are accredited (0-100).</summary>
    public required double AccreditedPercentage { get; init; }

    /// <summary>Highest-scoring firm in this location, if any.</summary>
    public string? TopFirm { get; init; }
}

/// <summary>
/// The full report turning raw scrape results into insight: headline totals,
/// per-location breakdown, and a national leaderboard.
/// </summary>
public sealed class SolicitorReport
{
    public required DateTimeOffset GeneratedAt { get; init; }

    /// <summary>Locations that were searched.</summary>
    public required IReadOnlyList<string> Locations { get; init; }

    public required int TotalSolicitors { get; init; }
    public required int TotalLocations { get; init; }

    /// <summary>Average rating across every rated firm in the search.</summary>
    public double? OverallAverageRating { get; init; }

    /// <summary>Per-location market breakdown.</summary>
    public required IReadOnlyList<LocationInsight> LocationInsights { get; init; }

    /// <summary>National leaderboard, best first.</summary>
    public required IReadOnlyList<RankedSolicitor> NationalRanking { get; init; }

    /// <summary>Locations that failed to scrape, with their error messages.</summary>
    public IReadOnlyList<string> FailedLocations { get; init; } = [];
}

namespace ScraperApi.Domain;

/// <summary>
/// The outcome of scraping a single location. Captures success/failure and
/// timing so the API can return partial results when one location fails
/// without aborting the entire search.
/// </summary>
public sealed class LocationSearchResult
{
    /// <summary>Location used in the search.</summary>
    public required string Location { get; init; }

    /// <summary>Indicates whether the location search was successful.</summary>
    public required bool Success { get; init; }

    /// <summary>Error message when <see cref="Success"/> is false.</summary>
    public string? Error { get; init; }

    /// <summary>Solicitors found for this location (empty on failure).</summary>
    public IReadOnlyList<Solicitor> Solicitors { get; init; } = [];

    /// <summary>How long the scrape took for this location.</summary>
    public TimeSpan Duration { get; init; }

    public static LocationSearchResult Ok(
        string location,
        IReadOnlyList<Solicitor> solicitors,
        TimeSpan duration) => new()
        {
            Location = location,
            Success = true,
            Solicitors = solicitors,
            Duration = duration,
        };

    public static LocationSearchResult Fail(
        string location,
        string error,
        TimeSpan duration) => new()
        {
            Location = location,
            Success = false,
            Error = error,
            Duration = duration,
        };
}

using ScraperApi.Domain;

namespace ScraperApi.Application;

/// <summary>
/// The outcome of a search workflow: the insight report, any newly-appeared
/// firms versus the previous run, and when that previous run happened. This is
/// the Application-layer result; the presentation layer maps it to its own
/// transport DTO so the use case stays reusable outside HTTP.
/// </summary>
public sealed class SearchSolicitorsResult
{
    public required SolicitorReport Report { get; init; }
    public required IReadOnlyList<NewSolicitorAlert> NewSolicitors { get; init; }

    /// <summary>
    /// When the previous search run happened, or <c>null</c> on the first ever
    /// run.
    /// </summary>
    public DateTimeOffset? LastSearchAt { get; init; }
}

/// <summary>
/// Coordinates the end-to-end "search solicitors" use case: scrape the
/// requested locations, detect newly-appeared firms against the previous run,
/// persist this run, and build the insight report. Kept free of any transport
/// concern so it can be driven from an HTTP controller, a CLI, a scheduled job,
/// or a test.
/// </summary>
public interface ISearchSolicitorsService
{
    /// <summary>
    /// Runs the search workflow for the given locations. When the list is empty
    /// the CEO's default locations are used.
    /// </summary>
    Task<SearchSolicitorsResult> SearchAsync(
        IReadOnlyList<string> locations,
        CancellationToken cancellationToken = default);
}

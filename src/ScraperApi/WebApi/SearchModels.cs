using ScraperApi.Domain;

namespace ScraperApi.WebApi;

/// <summary>Request body for a conveyancing search.</summary>
public sealed class SearchRequest
{
    /// <summary>Locations to search. When empty, the server uses its defaults.</summary>
    public List<string> Locations { get; init; } = [];
}

/// <summary>Response: the insight report, new-solicitor alerts, and last-run time.</summary>
public sealed class SearchResponse
{
    public required SolicitorReport Report { get; init; }
    public required IReadOnlyList<NewSolicitorAlert> NewSolicitors { get; init; }

    /// <summary>
    /// When the previous search run happened, or <c>null</c> on the first ever
    /// run. Lets the SPA show "new since the last search on {date}".
    /// </summary>
    public DateTimeOffset? LastSearchAt { get; init; }
}

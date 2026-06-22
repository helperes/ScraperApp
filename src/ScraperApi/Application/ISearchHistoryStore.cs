using ScraperApi.Domain;

namespace ScraperApi.Application;

/// <summary>
/// Persists search snapshots and detects newly-appeared firms across runs.
/// Implemented over EF Core but abstracted so the storage provider can change
/// (in-memory, SQL Express/LocalDB, Postgres) without affecting callers.
/// </summary>
public interface ISearchHistoryStore
{
    /// <summary>
    /// Compares the supplied results against the most recent prior snapshot for
    /// each location and returns firms that are newly present.
    /// </summary>
    Task<IReadOnlyList<NewSolicitorAlert>> DetectNewSolicitorsAsync(
        IReadOnlyList<LocationSearchResult> results,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns the timestamp of the most recent snapshot already on record, or
    /// <c>null</c> when nothing has ever been searched. Call this before
    /// <see cref="SaveSnapshotAsync"/> to learn when the previous run happened.
    /// </summary>
    Task<DateTimeOffset?> GetLastSearchTimeAsync(
        CancellationToken cancellationToken = default);

    /// <summary>Persists the supplied results as a new snapshot run.</summary>
    Task SaveSnapshotAsync(
        IReadOnlyList<LocationSearchResult> results,
        CancellationToken cancellationToken = default);
}

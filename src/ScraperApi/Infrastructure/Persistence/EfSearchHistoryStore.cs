using Microsoft.EntityFrameworkCore;
using ScraperApi.Application;
using ScraperApi.Domain;

namespace ScraperApi.Infrastructure.Persistence;

/// <summary>
/// EF Core-backed history store. Detects new firms by comparing the current
/// results to the most recent previous snapshot run per location, then records
/// the current results as a fresh snapshot. A location that has never been
/// searched before has no prior snapshot, so all of its firms are flagged as
/// new.
/// </summary>
public sealed class EfSearchHistoryStore : ISearchHistoryStore
{
    private readonly HistoryDbContext _db;

    public EfSearchHistoryStore(HistoryDbContext db) => _db = db;

    public async Task<IReadOnlyList<NewSolicitorAlert>> DetectNewSolicitorsAsync(
        IReadOnlyList<LocationSearchResult> results,
        CancellationToken cancellationToken = default)
    {
        var alerts = new List<NewSolicitorAlert>();

        foreach (var result in results.Where(r => r.Success))
        {
            var locationKey = result.Location.ToLowerInvariant();

            // Most recent prior run for this location (if any).
            var lastCapturedAt = await _db.Snapshots
                .Where(s => s.Location == locationKey)
                .OrderByDescending(s => s.CapturedAt)
                .Select(s => (DateTimeOffset?)s.CapturedAt)
                .FirstOrDefaultAsync(cancellationToken);

            // For a location we have never searched before there is no prior
            // snapshot, so the previous set stays empty and every firm is
            // treated as new. For a location we have seen, we diff against the
            // firms captured in its most recent run.
            var previousSet = lastCapturedAt is null
                ? new HashSet<string>()
                : (await _db.Snapshots
                    .Where(s => s.Location == locationKey && s.CapturedAt == lastCapturedAt)
                    .Select(s => s.NameKey)
                    .ToListAsync(cancellationToken))
                    .ToHashSet();

            foreach (var firm in result.Solicitors)
            {
                if (!previousSet.Contains(firm.Name.ToLowerInvariant()))
                {
                    alerts.Add(new NewSolicitorAlert
                    {
                        Location = result.Location,
                        Name = firm.Name,
                        Rating = firm.Rating,
                        ReviewCount = firm.ReviewCount,
                        Phone = firm.Phone,
                        Website = firm.Website,
                        ProfileUrl = firm.ProfileUrl,
                    });
                }
            }
        }

        // Surface the highest-rated new firms first; unrated firms sink to the
        // bottom, with review count then name as deterministic tie-breakers.
        return alerts
            .OrderByDescending(a => a.Rating ?? double.MinValue)
            .ThenByDescending(a => a.ReviewCount ?? 0)
            .ThenBy(a => a.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public async Task<DateTimeOffset?> GetLastSearchTimeAsync(
        CancellationToken cancellationToken = default)
    {
        // No snapshots yet means nothing has ever been searched.
        if (!await _db.Snapshots.AnyAsync(cancellationToken))
        {
            return null;
        }

        return await _db.Snapshots
            .MaxAsync(s => s.CapturedAt, cancellationToken);
    }

    public async Task SaveSnapshotAsync(
        IReadOnlyList<LocationSearchResult> results,
        CancellationToken cancellationToken = default)
    {
        var capturedAt = DateTimeOffset.UtcNow;

        foreach (var result in results.Where(r => r.Success))
        {
            var locationKey = result.Location.ToLowerInvariant();

            foreach (var firm in result.Solicitors)
            {
                _db.Snapshots.Add(new SolicitorSnapshot
                {
                    Location = locationKey,
                    NameKey = firm.Name.ToLowerInvariant(),
                    DisplayName = firm.Name,
                    Rating = firm.Rating,
                    ReviewCount = firm.ReviewCount,
                    CapturedAt = capturedAt,
                });
            }
        }

        await _db.SaveChangesAsync(cancellationToken);
    }
}

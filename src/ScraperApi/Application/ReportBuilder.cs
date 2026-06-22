using ScraperApi.Domain;

namespace ScraperApi.Application;

/// <summary>
/// Builds the insight report. The national ranking uses a Bayesian-weighted
/// score (the technique behind IMDb's Top 250) so that a 5-star firm with a
/// handful of reviews does not outrank a 4.5-star firm with thousands. This
/// turns the raw listings into a defensible "who should the sales team call
/// first" leaderboard.
/// </summary>
public sealed class ReportBuilder : IReportBuilder
{
    /// <summary>Minimum reviews required before a rating is considered "confident".</summary>
    private const double ConfidenceThreshold = 50d;

    public SolicitorReport Build(IReadOnlyList<LocationSearchResult> results)
    {
        var successful = results.Where(r => r.Success).ToList();
        var allSolicitors = successful.SelectMany(r => r.Solicitors).ToList();

        var ratedSolicitors = allSolicitors
            .Where(s => s.Rating is not null)
            .ToList();

        // Global mean rating across all rated firms — the "prior" the Bayesian
        // score pulls low-volume firms toward.
        var globalMeanRating = ratedSolicitors.Count > 0
            ? ratedSolicitors.Average(s => s.Rating!.Value)
            : 0d;

        var nationalRanking = BuildRanking(allSolicitors, globalMeanRating);
        var locationInsights = BuildLocationInsights(successful, nationalRanking);

        return new SolicitorReport
        {
            GeneratedAt = DateTimeOffset.UtcNow,
            Locations = successful.Select(r => r.Location).ToList(),
            TotalSolicitors = allSolicitors.Count,
            TotalLocations = successful.Count,
            OverallAverageRating = ratedSolicitors.Count > 0
                ? Math.Round(globalMeanRating, 2)
                : null,
            LocationInsights = locationInsights,
            NationalRanking = nationalRanking,
            FailedLocations = results
                .Where(r => !r.Success)
                .Select(r => $"{r.Location}: {r.Error}")
                .ToList(),
        };
    }

    private static IReadOnlyList<RankedSolicitor> BuildRanking(
        IReadOnlyList<Solicitor> solicitors,
        double globalMeanRating)
    {
        var ranked = solicitors
            .Select(s => new
            {
                Solicitor = s,
                Score = WeightedScore(s, globalMeanRating),
            })
            .OrderByDescending(x => x.Score)
            .ThenByDescending(x => x.Solicitor.ReviewCount ?? 0)
            .ThenBy(x => x.Solicitor.Name, StringComparer.OrdinalIgnoreCase)
            .Select((x, index) => new RankedSolicitor
            {
                Rank = index + 1,
                Name = x.Solicitor.Name,
                Location = x.Solicitor.Location,
                Rating = x.Solicitor.Rating,
                ReviewCount = x.Solicitor.ReviewCount,
                Score = Math.Round(x.Score, 3),
                Phone = x.Solicitor.Phone,
                Website = x.Solicitor.Website,
                ProfileUrl = x.Solicitor.ProfileUrl,
            })
            .ToList();

        return ranked;
    }

    /// <summary>
    /// Bayesian-weighted rating:
    ///   score = (v / (v + m)) * R + (m / (v + m)) * C
    /// where R = firm rating, v = firm review count, C = global mean rating,
    /// m = confidence threshold. Unrated firms score 0 so they sink to the
    /// bottom of the leaderboard.
    /// </summary>
    private static double WeightedScore(Solicitor s, double globalMeanRating)
    {
        if (s.Rating is null)
        {
            return 0d;
        }

        double r = s.Rating.Value;
        double v = s.ReviewCount ?? 0;
        double m = ConfidenceThreshold;
        double c = globalMeanRating;

        return (v / (v + m) * r) + (m / (v + m) * c);
    }

    private static IReadOnlyList<LocationInsight> BuildLocationInsights(
        IReadOnlyList<LocationSearchResult> successful,
        IReadOnlyList<RankedSolicitor> nationalRanking)
    {
        var topByLocation = nationalRanking
            .GroupBy(r => r.Location)
            .ToDictionary(g => g.Key, g => g.OrderBy(r => r.Rank).First().Name);

        return successful
            .Select(result =>
            {
                var firms = result.Solicitors;
                var rated = firms.Where(f => f.Rating is not null).ToList();
                var accredited = firms.Count(f => f.QualityMarks.Count > 0);

                return new LocationInsight
                {
                    Location = result.Location,
                    SolicitorCount = firms.Count,
                    AverageRating = rated.Count > 0
                        ? Math.Round(rated.Average(f => f.Rating!.Value), 2)
                        : null,
                    AccreditedCount = accredited,
                    AccreditedPercentage = firms.Count > 0
                        ? Math.Round(accredited * 100d / firms.Count, 1)
                        : 0d,
                    TopFirm = topByLocation.TryGetValue(result.Location, out var top)
                        ? top
                        : null,
                };
            })
            .OrderByDescending(i => i.SolicitorCount)
            .ToList();
    }
}

namespace ScraperApi.Infrastructure.Persistence;

/// <summary>
/// A persisted snapshot row: one solicitor as captured for a location on a
/// given run. The history store writes these per search so later runs can be
/// diffed against earlier ones to detect newly-appeared firms.
/// </summary>
public sealed class SolicitorSnapshot
{
    public int Id { get; set; }

    /// <summary>Location searched, normalised to lower-case for matching.</summary>
    public required string Location { get; set; }

    /// <summary>Firm name, normalised to lower-case for matching.</summary>
    public required string NameKey { get; set; }

    /// <summary>Firm name as displayed.</summary>
    public required string DisplayName { get; set; }

    public double? Rating { get; set; }

    public int? ReviewCount { get; set; }

    /// <summary>UTC timestamp of the run that produced this snapshot.</summary>
    public DateTimeOffset CapturedAt { get; set; }
}

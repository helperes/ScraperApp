namespace ScraperApi.Domain;

/// <summary>
/// Firms that appeared in the latest run but were absent from the previous
/// snapshot for the same location — the "new solicitor" alert.
/// </summary>
public sealed class NewSolicitorAlert
{
    public required string Location { get; init; }
    public required string Name { get; init; }
    public double? Rating { get; init; }
    public int? ReviewCount { get; init; }
    public string? Phone { get; init; }
    public string? Website { get; init; }
    public string? ProfileUrl { get; init; }
}

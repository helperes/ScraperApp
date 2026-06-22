namespace ScraperApi.Domain;

/// <summary>
/// A single solicitor firm scraped from chosen website location listing.
/// Optional fields are nullable because the source listings frequently omit
/// ratings, phone numbers, review counts and accreditations.
/// </summary>
public sealed class Solicitor
{
    /// <summary>Firm name (always present).</summary>
    public required string Name { get; init; }

    /// <summary>Location this firm was found under (e.g. "London").</summary>
    public required string Location { get; init; }

    /// <summary>Phone number, digits as published. Null when not listed.</summary>
    public string? Phone { get; init; }

    /// <summary>Postal address as published. Null when not listed.</summary>
    public string? Address { get; init; }

    /// <summary>URL to the firm's profile page from the scraped website. Null when not listed.</summary>
    public string? ProfileUrl { get; init; }

    /// <summary>External firm website. Null when not listed.</summary>
    public string? Website { get; init; }

    /// <summary>Short marketing description. Null when not listed.</summary>
    public string? Description { get; init; }

    /// <summary>Star rating 0-5 (may be fractional, e.g. 4.5). Null when the firm has no rating.</summary>
    public double? Rating { get; init; }

    /// <summary>Number of reviews behind the rating. Null when not listed.</summary>
    public int? ReviewCount { get; init; }

    /// <summary>Law Society quality marks / accreditations the firm holds.</summary>
    public IReadOnlyList<string> QualityMarks { get; init; } = [];
}

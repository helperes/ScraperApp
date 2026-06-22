namespace ScraperApi.Domain;

/// <summary>
/// The CEO's default conveyancing target locations. Centralised so the API,
/// the SPA's initial list and any seed data all agree.
/// </summary>
public static class DefaultLocations
{
    public static IReadOnlyList<string> All { get; } =
    [
        "London",
        "Birmingham",
        "Leeds",
        "Manchester",
        "Sheffield",
        "Bradford",
        "Liverpool",
        "Bristol",
    ];
}

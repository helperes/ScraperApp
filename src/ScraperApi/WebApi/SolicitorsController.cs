using Microsoft.AspNetCore.Mvc;
using ScraperApi.Application;
using ScraperApi.Domain;

namespace ScraperApi.WebApi;

/// <summary>
/// API for the SPA: exposes the default locations and runs a conveyancing
/// search that scrapes, reports, and surfaces new-solicitor alerts.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public sealed class SolicitorsController : ControllerBase
{
    private readonly ISearchSolicitorsService _searchService;

    public SolicitorsController(ISearchSolicitorsService searchService)
    {
        _searchService = searchService;
    }

    /// <summary>Returns the CEO's default conveyancing locations.</summary>
    [HttpGet("locations")]
    public ActionResult<IReadOnlyList<string>> GetDefaultLocations()
        => Ok(DefaultLocations.All);

    /// <summary>
    /// Scrapes the requested locations, builds the insight report, detects any
    /// newly-appeared firms versus the previous run, and records this run.
    /// </summary>
    [HttpPost("search")]
    public async Task<ActionResult<SearchResponse>> Search(
        [FromBody] SearchRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _searchService.SearchAsync(request.Locations, cancellationToken);

        return Ok(new SearchResponse
        {
            Report = result.Report,
            NewSolicitors = result.NewSolicitors,
            LastSearchAt = result.LastSearchAt,
        });
    }
}

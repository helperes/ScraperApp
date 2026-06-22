using ScraperApi.Infrastructure;
using Xunit;

namespace ScraperApi.Tests;

/// <summary>
/// Tests for the hand-rolled <see cref="SolicitorParser"/>. Each case feeds a
/// representative <c>result-item</c> block (shaped exactly as the string-scanning
/// logic expects) and asserts the extracted fields, including the awkward bits:
/// half-star ratings, the "(N)" review count, relative-to-absolute profile URLs,
/// and the newline-delimited quality-mark title.
/// </summary>
public sealed class SolicitorParserTests
{
    private static readonly SolicitorParser Parser = new();

    // A complete firm with every optional field populated.
    private const string CompleteListing = @"
<div class=""result-item"">
  <span class=""h2"">Alpha Legal LLP</span>
  <span class=""rev-results""><i class=""star-full""></i><i class=""star-full""></i><i class=""star-full""></i><i class=""star-full""></i><i class=""star-half""></i> (128)</span>
  <a href=""tel:02012345678"">020 1234 5678</a>
  <address>1 King Street, London EC1</address>
  <a href=""/profile/alpha-legal"" class=""link-map"">View profile</a>
  <a href=""https://alpha-legal.example"">Website</a>
  <p>Specialists in residential conveyancing.</p>
  <span class=""greentick"" title=""This firm hold the following quality marks
Conveyancing Quality
Lexcel""></span>
</div>";

    [Fact]
    public void Parse_extracts_every_field_from_a_complete_listing()
    {
        var firm = Assert.Single(Parser.Parse(CompleteListing, "London"));

        Assert.Equal("Alpha Legal LLP", firm.Name);
        Assert.Equal("London", firm.Location);
        Assert.Equal("020 1234 5678", firm.Phone);
        Assert.Equal("1 King Street, London EC1", firm.Address);
        Assert.Equal("https://www.solicitors.com/profile/alpha-legal", firm.ProfileUrl);
        Assert.Equal("https://alpha-legal.example", firm.Website);
        Assert.Equal("Specialists in residential conveyancing.", firm.Description);
        Assert.Equal(4.5, firm.Rating);
        Assert.Equal(128, firm.ReviewCount);
        Assert.Equal(new[] { "Conveyancing Quality", "Lexcel" }, firm.QualityMarks);
    }

    [Fact]
    public void Parse_returns_empty_when_html_is_empty()
    {
        Assert.Empty(Parser.Parse(string.Empty, "London"));
    }

    [Fact]
    public void Parse_ignores_blocks_that_have_no_firm_name()
    {
        // A result-item without a <span class="h2"> is not a real entry.
        const string html = @"<div class=""result-item""><address>Nowhere</address></div>";

        Assert.Empty(Parser.Parse(html, "London"));
    }

    [Fact]
    public void Parse_leaves_optional_fields_null_when_they_are_absent()
    {
        const string html = @"<div class=""result-item""><span class=""h2"">Bare Firm</span></div>";

        var firm = Assert.Single(Parser.Parse(html, "Leeds"));

        Assert.Equal("Bare Firm", firm.Name);
        Assert.Equal("Leeds", firm.Location);
        Assert.Null(firm.Phone);
        Assert.Null(firm.Address);
        Assert.Null(firm.ProfileUrl);
        Assert.Null(firm.Website);
        Assert.Null(firm.Description);
        Assert.Null(firm.Rating);
        Assert.Null(firm.ReviewCount);
        Assert.Empty(firm.QualityMarks);
    }

    [Fact]
    public void Parse_reads_full_star_rating_and_review_count()
    {
        const string html = @"
<div class=""result-item"">
  <span class=""h2"">Five Star Law</span>
  <span class=""rev-results""><i class=""star-full""></i><i class=""star-full""></i><i class=""star-full""></i><i class=""star-full""></i><i class=""star-full""></i> (2000)</span>
</div>";

        var firm = Assert.Single(Parser.Parse(html, "Manchester"));

        Assert.Equal(5.0, firm.Rating);
        Assert.Equal(2000, firm.ReviewCount);
    }

    [Fact]
    public void Parse_decodes_entities_and_collapses_whitespace_in_the_name()
    {
        const string html = @"<div class=""result-item""><span class=""h2"">Smith   &amp;   Co   Solicitors</span></div>";

        var firm = Assert.Single(Parser.Parse(html, "Bristol"));

        Assert.Equal("Smith & Co Solicitors", firm.Name);
    }

    [Fact]
    public void Parse_reads_multiple_firms_in_document_order()
    {
        const string html = @"
<div class=""result-item""><span class=""h2"">First Firm</span></div>
<div class=""result-item""><span class=""h2"">Second Firm</span></div>";

        var firms = Parser.Parse(html, "Sheffield");

        Assert.Equal(2, firms.Count);
        Assert.Equal("First Firm", firms[0].Name);
        Assert.Equal("Second Firm", firms[1].Name);
    }
}

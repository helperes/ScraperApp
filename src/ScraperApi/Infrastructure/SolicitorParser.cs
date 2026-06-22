using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using ScraperApi.Application;
using ScraperApi.Domain;

namespace ScraperApi.Infrastructure;

/// <summary>
/// Hand-rolled parser for solicitors.com location listings. Deliberately uses
/// only string scanning (no HTML libraries) so the extraction logic is explicit.
/// Regex is used solely to normalise whitespace, not to parse structure.
///
/// Each firm is wrapped in <c>&lt;div class="result-item"&gt;</c>. Within a block:
///   name        = text of &lt;span class="h2"&gt;
///   rating      = count(star-full) + 0.5*count(star-half) inside rev-results
///   reviewCount = number in (parentheses) inside rev-results
///   phone       = inner text of the tel: anchor
///   address     = text of &lt;address&gt;
///   profileUrl  = href of the link-map anchor (made absolute)
///   website     = href of the "Website" anchor
///   description = first &lt;p&gt; after the address
///   marks       = lines of the greentick title attribute
/// Rating, review count, phone and marks are frequently absent.
/// </summary>
public sealed partial class SolicitorParser : ISolicitorParser
{
    private const string BaseUrl = "https://www.solicitors.com";
    private const string ItemMarker = "class=\"result-item\"";

    public IReadOnlyList<Solicitor> Parse(string html, string location)
    {
        if (string.IsNullOrEmpty(html))
        {
            return [];
        }

        var solicitors = new List<Solicitor>();

        foreach (var block in SplitIntoBlocks(html))
        {
            var name = Clean(ExtractName(block));
            if (string.IsNullOrEmpty(name))
            {
                continue; // not a real entry without a name
            }

            var (rating, reviewCount) = ExtractRating(block);

            solicitors.Add(new Solicitor
            {
                Name = name,
                Location = location,
                Phone = Clean(ExtractPhone(block)),
                Address = Clean(ElementText(block, "address")),
                ProfileUrl = ToAbsolute(ExtractProfileUrl(block)),
                Website = ExtractWebsite(block),
                Description = Clean(ExtractDescription(block)),
                Rating = rating,
                ReviewCount = reviewCount,
                QualityMarks = ExtractQualityMarks(block),
            });
        }

        return solicitors;
    }

    /// <summary>Splits the document into one substring per result-item block.</summary>
    private static IEnumerable<string> SplitIntoBlocks(string html)
    {
        var starts = new List<int>();
        var i = 0;
        while ((i = html.IndexOf(ItemMarker, i, StringComparison.Ordinal)) >= 0)
        {
            starts.Add(i);
            i += ItemMarker.Length;
        }

        for (var k = 0; k < starts.Count; k++)
        {
            var start = starts[k];
            var end = (k + 1 < starts.Count) ? starts[k + 1] : html.Length;
            yield return html.Substring(start, end - start);
        }
    }

    private static string? ExtractName(string block)
    {
        // <span class="h2">Name<div ...>  OR  <span class="h2">Name</span>
        var idx = block.IndexOf("class=\"h2\"", StringComparison.Ordinal);
        if (idx < 0)
        {
            return null;
        }

        var gt = block.IndexOf('>', idx);
        if (gt < 0)
        {
            return null;
        }

        var lt = block.IndexOf('<', gt + 1);
        return lt < 0 ? null : block.Substring(gt + 1, lt - gt - 1);
    }

    /// <summary>Counts full/half stars and reads the review count from rev-results.</summary>
    private static (double? rating, int? reviewCount) ExtractRating(string block)
    {
        var scope = Between(block, "rev-results", "</span>");
        if (scope is null)
        {
            return (null, null);
        }

        var full = Count(scope, "star-full");
        var half = Count(scope, "star-half");
        double? rating = (full + half) > 0 ? full + (half * 0.5) : null;

        int? reviewCount = null;
        var open = scope.IndexOf('(');
        var close = open >= 0 ? scope.IndexOf(')', open + 1) : -1;
        if (open >= 0 && close > open)
        {
            var digits = new string(scope[(open + 1)..close].Where(char.IsDigit).ToArray());
            if (int.TryParse(digits, out var rc))
            {
                reviewCount = rc;
            }
        }

        return (rating, reviewCount);
    }

    private static string? ExtractPhone(string block)
    {
        var idx = block.IndexOf("href=\"tel:", StringComparison.Ordinal);
        if (idx < 0)
        {
            return null;
        }

        var gt = block.IndexOf('>', idx);
        if (gt < 0)
        {
            return null;
        }

        var lt = block.IndexOf('<', gt + 1);
        return lt < 0 ? null : block.Substring(gt + 1, lt - gt - 1);
    }

    private static string? ExtractProfileUrl(string block)
    {
        var idx = block.IndexOf("class=\"link-map\"", StringComparison.Ordinal);
        if (idx < 0)
        {
            return null;
        }

        var aStart = block.LastIndexOf("<a", idx, StringComparison.Ordinal);
        if (aStart < 0)
        {
            return null;
        }

        var tag = block.Substring(aStart, idx - aStart);
        return Attribute(tag, "href");
    }

    private static string? ExtractWebsite(string block)
    {
        var idx = block.IndexOf("Website</a>", StringComparison.Ordinal);
        if (idx < 0)
        {
            return null;
        }

        var aStart = block.LastIndexOf("<a", idx, StringComparison.Ordinal);
        if (aStart < 0)
        {
            return null;
        }

        var tag = block.Substring(aStart, idx - aStart);
        var href = Attribute(tag, "href");
        return string.IsNullOrWhiteSpace(href) ? null : href;
    }

    private static string? ExtractDescription(string block)
    {
        var addrEnd = block.IndexOf("</address>", StringComparison.Ordinal);
        var from = addrEnd >= 0 ? addrEnd : 0;
        return ElementText(block, "p", from);
    }

    private static IReadOnlyList<string> ExtractQualityMarks(string block)
    {
        var idx = block.IndexOf("greentick", StringComparison.Ordinal);
        if (idx < 0)
        {
            return [];
        }

        var title = Attribute(block[idx..], "title");
        if (string.IsNullOrWhiteSpace(title))
        {
            return [];
        }

        return title
            .Split('\n')
            .Select(line => Clean(line) ?? string.Empty)
            .Where(line => line.Length > 0 &&
                           !line.Contains("hold the following quality marks", StringComparison.OrdinalIgnoreCase))
            .ToList();
    }

    // ---- generic string helpers (no HTML library) ----

    private static string? Between(string source, string start, string end)
    {
        var s = source.IndexOf(start, StringComparison.Ordinal);
        if (s < 0)
        {
            return null;
        }

        s += start.Length;
        var e = source.IndexOf(end, s, StringComparison.Ordinal);
        return e < 0 ? null : source.Substring(s, e - s);
    }

    private static string? Attribute(string tag, string name)
    {
        var token = name + "=\"";
        var s = tag.IndexOf(token, StringComparison.Ordinal);
        if (s < 0)
        {
            return null;
        }

        s += token.Length;
        var e = tag.IndexOf('"', s);
        return e < 0 ? null : tag.Substring(s, e - s);
    }

    /// <summary>Returns inner text of the first &lt;tag ...&gt;...&lt;/tag&gt; from an index.</summary>
    private static string? ElementText(string source, string tag, int from = 0)
    {
        var open = "<" + tag;
        var s = source.IndexOf(open, from, StringComparison.Ordinal);
        if (s < 0)
        {
            return null;
        }

        var gt = source.IndexOf('>', s);
        if (gt < 0)
        {
            return null;
        }

        var e = source.IndexOf("</" + tag + ">", gt, StringComparison.Ordinal);
        return e < 0 ? null : source.Substring(gt + 1, e - gt - 1);
    }

    private static int Count(string haystack, string needle)
    {
        int count = 0, i = 0;
        while ((i = haystack.IndexOf(needle, i, StringComparison.Ordinal)) >= 0)
        {
            count++;
            i += needle.Length;
        }

        return count;
    }

    private static string? ToAbsolute(string? url)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return null;
        }

        return url.StartsWith('/') ? BaseUrl + url : url;
    }

    /// <summary>Decodes HTML entities and collapses whitespace; null/empty -> null.</summary>
    private static string? Clean(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return null;
        }

        var decoded = WebUtility.HtmlDecode(value);
        var collapsed = WhitespaceRegex().Replace(decoded, " ").Trim();
        return collapsed.Length == 0 ? null : collapsed;
    }

    [GeneratedRegex(@"\s+")]
    private static partial Regex WhitespaceRegex();
}

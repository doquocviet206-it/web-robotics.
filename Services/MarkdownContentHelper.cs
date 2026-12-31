using System.Net;
using System.Text;
using System.Text.RegularExpressions;

namespace web_robotics.Services;

public static partial class MarkdownContentHelper
{
    [GeneratedRegex(@"^!\[(?<alt>.*)\]\((?<url>[^)\s]+)\)$")]
    private static partial Regex ImageLineRegex();

    [GeneratedRegex(@"^\[(?<label>[^\]]+)\]\((?<url>[^)\s]+)\)$")]
    private static partial Regex LinkLineRegex();

    // Layout coordinates are in an 800-unit page. Only bounded integers enter CSS.
    [GeneratedRegex(@"^<!--rl1:(?<x>[0-9]{1,3}),(?<y>[0-9]{1,6}),(?<w>[0-9]{1,3}),(?<size>[0-9]{2}),(?<align>[012]),(?<bold>[01])-->\n", RegexOptions.Multiline)]
    private static partial Regex LayoutMarker();

    // Search visible labels and captions without indexing upload paths or editor coordinates.
    public static string SearchText(string content)
    {
        var text = LayoutMarker().Replace(content.ReplaceLineEndings("\n"), "");
        return string.Join(' ', text.Split('\n').Select(line =>
        {
            var trimmed = line.Trim();
            var image = ImageLineRegex().Match(trimmed);
            if (image.Success) return image.Groups["alt"].Value;
            var link = LinkLineRegex().Match(trimmed);
            return link.Success ? link.Groups["label"].Value : trimmed;
        }));
    }

    public static string RenderWithImages(string? content, bool includeImageContent = false, string? localImageOrigin = null)
    {
        if (string.IsNullOrEmpty(content)) return string.Empty;

        content = content.Replace("\r\n", "\n");
        if (!content.StartsWith("<!--rl1:", StringComparison.Ordinal))
            return RenderBlock(content, includeImageContent, localImageOrigin);

        var markers = LayoutMarker().Matches(content);
        if (markers.Count == 0 || markers[0].Index != 0)
            return RenderBlock(content, includeImageContent, localImageOrigin);

        var blocks = new List<(int Y, int X, string Html)>();
        for (var i = 0; i < markers.Count; i++)
        {
            var marker = markers[i];
            var start = marker.Index + marker.Length;
            var end = i + 1 < markers.Count ? markers[i + 1].Index : content.Length;
            var html = RenderBlock(content[start..end].TrimEnd('\n'), includeImageContent, localImageOrigin);
            int Number(string name) => int.Parse(marker.Groups[name].Value);
            var width = Math.Clamp(Number("w"), 96, 800);
            var x = Math.Min(Number("x"), 800 - width);
            var y = Math.Min(Number("y"), 100000);
            var size = Math.Clamp(Number("size"), 12, 64);
            var align = Number("align") switch { 1 => "center", 2 => "right", _ => "left" };
            var weight = Number("bold") == 1 ? 700 : 400;
            var style = $"--lx:{x};--ly:{y};--lw:{width};--ls:{size};text-align:{align};font-weight:{weight};z-index:{i}";
            blocks.Add((y, x, $"<div class=\"layout-object\" style=\"{style}\">{html}</div>"));
        }
        // Narrow screens and print use reading order, independently of layer order.
        return "<div class=\"content-layout\">" +
            string.Concat(blocks.OrderBy(b => b.Y).ThenBy(b => b.X).Select(b => b.Html)) + "</div>";
    }

    private static string RenderBlock(string content, bool includeImageContent, string? localImageOrigin)
    {
        var sb = new StringBuilder();
        var lines = content.Split('\n');
        for (var i = 0; i < lines.Length; i++)
        {
            var trimmed = lines[i].Trim();
            var match = ImageLineRegex().Match(trimmed);
            if (match.Success && IsSafeUrl(match.Groups["url"].Value))
            {
                var alt = WebUtility.HtmlEncode(match.Groups["alt"].Value);
                var source = match.Groups["url"].Value;
                var url = WebUtility.HtmlEncode(source.StartsWith('/') ? localImageOrigin + source : source);
                sb.Append("<figure class=\"my-3 text-center\">");
                sb.Append($"<img src=\"{url}\" alt=\"{alt}\" class=\"img-fluid rounded-4 border border-secondary shadow-sm\" style=\"max-height:460px;object-fit:contain;\" />");
                if (!string.IsNullOrWhiteSpace(alt))
                {
                    sb.Append($"<figcaption class=\"fs-xs text-secondary mt-2\">{alt}</figcaption>");
                }
                sb.Append("</figure>");
                if (includeImageContent && i + 1 < lines.Length && lines[i + 1].StartsWith("> ", StringComparison.Ordinal))
                {
                    var paragraphs = new List<string>();
                    while (i + 1 < lines.Length && lines[i + 1].StartsWith("> ", StringComparison.Ordinal))
                        paragraphs.Add(lines[++i][2..]);
                    sb.Append("<p class=\"text-break\" style=\"white-space: pre-wrap\">");
                    sb.Append(WebUtility.HtmlEncode(string.Join("\n", paragraphs)));
                    sb.Append("</p>");
                }
            }
            else
            {
                var link = LinkLineRegex().Match(trimmed);
                if (link.Success && IsSafeUrl(link.Groups["url"].Value))
                {
                    var source = link.Groups["url"].Value;
                    var url = WebUtility.HtmlEncode(source.StartsWith('/') ? localImageOrigin + source : source);
                    var label = WebUtility.HtmlEncode(link.Groups["label"].Value);
                    sb.Append($"<a class=\"text-cyan\" href=\"{url}\">{label}</a>");
                }
                else
                {
                    sb.Append(WebUtility.HtmlEncode(lines[i]));
                }
                if (i < lines.Length - 1) sb.Append("<br/>");
            }
        }
        return sb.ToString();
    }

    public static bool IsSafeUrl(string url) =>
        !url.Any(char.IsControl) &&
        ((url.StartsWith('/') && !url.StartsWith("//") && !url.Contains('\\')) ||
         (Uri.TryCreate(url, UriKind.Absolute, out var uri) && uri.Scheme is "http" or "https"));
}

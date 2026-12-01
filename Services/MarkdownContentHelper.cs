using System.Net;
using System.Text;
using System.Text.RegularExpressions;

namespace web_robotics.Services;

public static partial class MarkdownContentHelper
{
    [GeneratedRegex(@"^!\[(?<alt>[^\]]*)\]\((?<url>[^)\s]+)\)$")]
    private static partial Regex ImageLineRegex();

    public static string RenderWithImages(string? content)
    {
        if (string.IsNullOrEmpty(content)) return string.Empty;

        var sb = new StringBuilder();
        var lines = content.Replace("\r\n", "\n").Split('\n');
        for (var i = 0; i < lines.Length; i++)
        {
            var trimmed = lines[i].Trim();
            var match = ImageLineRegex().Match(trimmed);
            if (match.Success && IsSafeUrl(match.Groups["url"].Value))
            {
                var alt = WebUtility.HtmlEncode(match.Groups["alt"].Value);
                var url = WebUtility.HtmlEncode(match.Groups["url"].Value);
                sb.Append("<figure class=\"my-3 text-center\">");
                sb.Append($"<img src=\"{url}\" alt=\"{alt}\" class=\"img-fluid rounded-4 border border-secondary shadow-sm\" style=\"max-height:460px;object-fit:contain;\" />");
                if (!string.IsNullOrWhiteSpace(alt))
                {
                    sb.Append($"<figcaption class=\"fs-xs text-secondary mt-2\">{alt}</figcaption>");
                }
                sb.Append("</figure>");
            }
            else
            {
                sb.Append(WebUtility.HtmlEncode(lines[i]));
                if (i < lines.Length - 1) sb.Append("<br/>");
            }
        }
        return sb.ToString();
    }

    private static bool IsSafeUrl(string url) =>
        (url.StartsWith('/') && !url.StartsWith("//") && !url.Contains('\\')) ||
        (Uri.TryCreate(url, UriKind.Absolute, out var uri) && uri.Scheme is "http" or "https");
}

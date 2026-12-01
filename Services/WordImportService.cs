using System.IO.Compression;
using System.Text;
using System.Xml.Linq;

namespace web_robotics.Services;

public sealed record WordImportResult(
    string Title,
    string Summary,
    string Body,
    string CoverImageUrl,
    List<string> ImageUrls);

public static class WordImportService
{
    private static readonly XNamespace W = "http://schemas.openxmlformats.org/wordprocessingml/2006/main";
    private static readonly XNamespace A = "http://schemas.openxmlformats.org/drawingml/2006/main";
    private static readonly XNamespace R = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
    private static readonly XNamespace V = "urn:schemas-microsoft-com:vml";

    private static readonly HashSet<string> AllowedImageExts = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".webp", ".gif"
    };

    public static async Task<WordImportResult> ParseDocxAsync(
        Stream docxStream,
        string webRootPath,
        CancellationToken cancellationToken = default)
    {
        using var zip = new ZipArchive(docxStream, ZipArchiveMode.Read, leaveOpen: false);

        var relTargets = new Dictionary<string, string>(StringComparer.Ordinal);
        var relsEntry = zip.GetEntry("word/_rels/document.xml.rels");
        if (relsEntry != null)
        {
            await using var relStream = relsEntry.Open();
            var relDoc = await XDocument.LoadAsync(relStream, LoadOptions.None, cancellationToken);
            foreach (var rel in relDoc.Descendants().Where(e => e.Name.LocalName == "Relationship"))
            {
                var id = rel.Attribute("Id")?.Value;
                var target = rel.Attribute("Target")?.Value;
                if (!string.IsNullOrEmpty(id) && !string.IsNullOrEmpty(target))
                {
                    relTargets[id] = target.TrimStart('/');
                }
            }
        }

        var savedRelImages = new Dictionary<string, string>(StringComparer.Ordinal);
        var allImages = new List<string>();
        var uploadDir = Path.Combine(webRootPath, "uploads", "posts");

        foreach (var (relId, target) in relTargets)
        {
            var entryPath = target.StartsWith("word/", StringComparison.OrdinalIgnoreCase)
                ? target
                : $"word/{target}";
            var mediaEntry = zip.GetEntry(entryPath);
            if (mediaEntry == null) continue;

            var ext = Path.GetExtension(entryPath);
            if (string.IsNullOrEmpty(ext) || !AllowedImageExts.Contains(ext)) continue;

            Directory.CreateDirectory(uploadDir);
            var fileName = $"{Guid.NewGuid():N}{ext.ToLowerInvariant()}";
            var destPath = Path.Combine(uploadDir, fileName);
            await using var inStream = mediaEntry.Open();
            await using var outStream = File.Create(destPath);
            await inStream.CopyToAsync(outStream, cancellationToken);

            var publicUrl = $"/uploads/posts/{fileName}";
            savedRelImages[relId] = publicUrl;
            allImages.Add(publicUrl);
        }

        var docEntry = zip.GetEntry("word/document.xml")
            ?? throw new InvalidDataException("Tệp Word không hợp lệ (thiếu word/document.xml).");

        await using var docStream = docEntry.Open();
        var doc = await XDocument.LoadAsync(docStream, LoadOptions.None, cancellationToken);

        var lines = new List<string>();
        string title = "";
        string summary = "";

        foreach (var p in doc.Descendants(W + "p"))
        {
            var text = string.Concat(p.Descendants(W + "t").Select(t => t.Value)).Trim();
            var embedIds = p.Descendants(A + "blip")
                .Select(b => b.Attribute(R + "embed")?.Value)
                .Concat(p.Descendants(V + "imagedata").Select(v => v.Attribute(R + "id")?.Value))
                .Where(id => !string.IsNullOrEmpty(id))
                .Distinct()
                .ToList();

            if (!string.IsNullOrWhiteSpace(text))
            {
                if (string.IsNullOrEmpty(title))
                {
                    title = text;
                }
                else
                {
                    if (string.IsNullOrEmpty(summary))
                    {
                        summary = text.Length > 280 ? text[..277] + "..." : text;
                    }
                    lines.Add(text);
                }
            }

            foreach (var rId in embedIds)
            {
                if (rId != null && savedRelImages.TryGetValue(rId, out var imgUrl))
                {
                    lines.Add($"![Ảnh từ Word]({imgUrl})");
                }
            }
        }

        var body = string.Join("\n\n", lines);
        var cover = allImages.FirstOrDefault() ?? "";
        return new WordImportResult(title, summary, body, cover, allImages);
    }
}

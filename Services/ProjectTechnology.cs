using System.Text.RegularExpressions;
using web_robotics.Models;

namespace web_robotics.Services;

// Use the same public record for the homepage filters, search and assistant.
// A project can use AI without having AI as its primary discipline.
public static class ProjectTechnology
{
    public static bool IsAiCategory(string? category) => ContentChoices.Domain(category) == ContentChoices.Domains[1];

    // Only the compiled chapters and resource labels are immutable. Re-read
    // edited descriptions and visibility from the current public record.
    private static readonly Dictionary<string, string> Chapters = LabProjectContent.GetProjects()
        .ToDictionary(p => p.Slug, p => string.Join('\n', LabProjectDetails.GetSections(p.Slug).SelectMany(ChapterText)
            .Concat(LabProjectContent.GetResources(p.Slug).Select(r => r.Title))));

    public static string Body(ProjectItem project) => string.Join('\n',
        Chapters.GetValueOrDefault(project.Slug, ""),
        MarkdownContentHelper.SearchText(LabProjectContent.VisibleDescription(project) ?? ""),
        project.ImageCaption, LabProjectContent.VisibleImageContent(project));

    private static readonly Regex AiTerm = new(
        @"\b(?:AI|A\.I\.?|ML|CNN|LLM|(?i:artificial intelligence|trí tuệ nhân tạo|machine learning|deep learning|học máy|học sâu|mạng nơ[- ]?ron|neural networks?|yolov?\d*[a-z]?|ai vision|camera ai))\b",
        RegexOptions.NonBacktracking | RegexOptions.CultureInvariant);
    private static readonly Regex Unconfirmed = new(
        @"\b(?:không|chưa|dự kiến|dự định|tương lai|sẽ|no|not|without|planned|future|will)\b[^.!?\n,]{0,48}$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.NonBacktracking);

    public static bool UsesAi(ProjectItem project) => AiEvidence(project) != null;

    public static string? AiEvidence(ProjectItem project, string? body = null)
    {
        var summary = string.Join('\n', project.Title, project.Category, project.TechStack,
            project.ShortDescription, project.Specifications, string.Join('\n', project.KeyFeatures));
        return Evidence(summary) ?? (IsAiCategory(project.Category) ? "AI" : Evidence(body ?? Body(project)));
    }

    private static string? Evidence(string text)
    {
        foreach (Match match in AiTerm.Matches(text))
        {
            var start = Math.Max(0, match.Index - 64);
            if (!Unconfirmed.IsMatch(text.AsSpan(start, match.Index - start))) return match.Value;
        }
        return null;
    }

    private static IEnumerable<string> ChapterText(LabProjectSection section)
    {
        yield return section.Title;
        foreach (var paragraph in section.Paragraphs) yield return paragraph;
        foreach (var figure in section.Figures) yield return $"{figure.Caption} {figure.Source}";
        if (section.Table is not { } table) yield break;
        yield return table.Caption;
        foreach (var cell in table.Columns.Concat(table.Rows.SelectMany(row => row))) yield return cell;
    }
}
